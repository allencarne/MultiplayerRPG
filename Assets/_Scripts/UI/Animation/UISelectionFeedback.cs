using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Selection and press feedback for a button, built for mouse and controller alike.
/// Hovering selects the button, so there is only ever one highlighted element (the EventSystem's
/// selection). The selected button springs bigger and lifts, its frame pulses, its text takes the
/// theme accent colour, and pressing squashes it. An optional target, such as a character
/// preview, hops while selected.
/// </summary>
/// <remarks>
/// The newer replacement for SelectedOnPointerEnter. Size mode grows the rect by whole pixels
/// instead of scaling, so pixel art stays sharp while grown.
/// </remarks>
[RequireComponent(typeof(Selectable))]
public class UISelectionFeedback : ThemedElement, IPointerEnterHandler, IPointerExitHandler, ISelectHandler,
    IDeselectHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    private const float SubmitKick = 14f;
    private const float PressFrequencyMultiplier = 1.6f;
    private const float PressDamping = 0.55f;
    private const float FrameFadeSpeed = 8f;

    [Header("Selection")]
    [Tooltip("Hovering with the mouse selects this, so mouse and controller share one selection.")]
    [SerializeField] private bool selectOnPointerEnter = true;
    [Tooltip("The mouse leaving clears the selection. For elements whose tooltip shows while selected, such as item slots.")]
    [SerializeField] private bool deselectOnPointerExit;

    [Header("Grow")]
    [SerializeField] private UIGrowStyle growStyle = UIGrowStyle.Auto;
    [Tooltip("Extra width and height when selected, in UI pixels.")]
    [SerializeField] private Vector2 growPixels = new Vector2(4f, 2f);
    [Tooltip("How far it rises when selected, in UI pixels. Size mode only.")]
    [SerializeField] private float liftPixels = 1f;
    [Tooltip("How much it shrinks while pressed, in UI pixels.")]
    [SerializeField] private float pressPixels = 2f;
    [Tooltip("Higher is snappier.")]
    [SerializeField] private float springFrequency = 5f;
    [Tooltip("Below 1 overshoots a little before settling.")]
    [SerializeField, Range(0.1f, 1f)] private float springDamping = 0.45f;

    [Header("Highlight")]
    [Tooltip("Optional outline that fades in and pulses while selected. Its colour follows the theme accent.")]
    [SerializeField] private Graphic selectionFrame;
    [SerializeField] private float framePulseSpeed = 5f;
    [SerializeField, Range(0f, 1f)] private float frameMinAlpha = 0.35f;
    [Tooltip("Texts that take the theme accent colour while selected. Empty = every text under this object.")]
    [SerializeField] private TMP_Text[] highlightTexts;

    [Header("Hop while selected")]
    [SerializeField] private RectTransform hopTarget;
    [SerializeField] private float hopPixels = 2f;
    [SerializeField] private float hopSpeed = 7f;

    private readonly UISpring selectSpring = new UISpring();
    private readonly UISpring pressSpring = new UISpring();

    private RectTransform rect;
    private Selectable selectable;
    private Vector2 restSize;
    private Vector2 restPosition;
    private Vector2 hopRestPosition;
    private bool hasRest;
    private bool usesScale;
    private bool isSelected;
    private bool isPressed;
    private float selectedAt;
    private float frameAlpha;
    private Color accentColor = Color.white;
    private Color[] restTextColors;

    private void Awake()
    {
        rect = (RectTransform)transform;
        selectable = GetComponent<Selectable>();
        if (highlightTexts == null || highlightTexts.Length == 0) highlightTexts = GetComponentsInChildren<TMP_Text>(true);
        restTextColors = new Color[highlightTexts.Length];
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!hasRest) CaptureRest();
        SetFrameAlpha(0f);
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject == gameObject) Select();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject == gameObject) eventSystem.SetSelectedGameObject(null);
        if (isSelected) RestoreTextColors();
        isSelected = false;
        isPressed = false;
        selectSpring.Snap(0f);
        pressSpring.Snap(0f);
        if (hasRest) ApplyShape();
        ApplyHop(0f);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        accentColor = theme.GetTextColor(UITextColorRole.Accent);
        SetFrameAlpha(frameAlpha);
        if (isSelected) SetTextColors(accentColor);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        EventSystem eventSystem = EventSystem.current;
        if (!selectOnPointerEnter || !selectable.IsInteractable() || eventSystem == null) return;
        if (IsOwnChildSelected(eventSystem)) return;
        eventSystem.SetSelectedGameObject(gameObject);
    }

    // Entering a child button from outside sends the enter to the child first, then to each parent.
    // Without this, a parent (such as a stat row) would take the selection straight back from its own
    // button, so the button turned yellow from hovering without getting its selected look.
    private bool IsOwnChildSelected(EventSystem eventSystem)
    {
        GameObject selected = eventSystem.currentSelectedGameObject;
        return selected != null && selected != gameObject && selected.transform.IsChildOf(transform);
    }

    // Controllers never send pointer exits, so their selection is unaffected.
    public void OnPointerExit(PointerEventData eventData)
    {
        EventSystem eventSystem = EventSystem.current;
        if (!deselectOnPointerExit || eventSystem == null || eventSystem.currentSelectedGameObject != gameObject) return;
        eventSystem.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData eventData) => Select();

    public void OnDeselect(BaseEventData eventData)
    {
        if (!isSelected) return;
        isSelected = false;
        isPressed = false;
        RestoreTextColors();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable.IsInteractable()) isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) => isPressed = false;

    // Keyboard and controller "submit" has no press-and-hold, so it gets a quick punch instead.
    public void OnSubmit(BaseEventData eventData)
    {
        if (selectable.IsInteractable()) pressSpring.Kick(SubmitKick);
    }

    private void Update()
    {
        bool isIdle = !isSelected && !selectSpring.IsMoving && !pressSpring.IsMoving && frameAlpha <= 0f
            && Mathf.Approximately(selectSpring.Value, 0f) && Mathf.Approximately(pressSpring.Value, 0f);
        if (isIdle) return;

        float deltaTime = Time.unscaledDeltaTime;
        selectSpring.Step(isSelected ? 1f : 0f, springFrequency, springDamping, deltaTime);
        pressSpring.Step(isPressed ? 1f : 0f, springFrequency * PressFrequencyMultiplier, PressDamping, deltaTime);
        ApplyShape();
        UpdateFrame(deltaTime);
        ApplyHop(isSelected ? Time.unscaledTime - selectedAt : 0f);
    }

    private void Select()
    {
        if (isSelected) return;
        isSelected = true;
        selectedAt = Time.unscaledTime;
        SaveTextColors();
        SetTextColors(accentColor);
    }

    private void CaptureRest()
    {
        restSize = rect.sizeDelta;
        restPosition = rect.anchoredPosition;
        if (hopTarget != null) hopRestPosition = hopTarget.anchoredPosition;
        usesScale = growStyle == UIGrowStyle.Scale
            || (growStyle == UIGrowStyle.Auto && transform.parent != null && transform.parent.GetComponent<LayoutGroup>() != null);
        hasRest = true;
    }

    private void ApplyShape()
    {
        Vector2 extra = growPixels * selectSpring.Value - Vector2.one * (pressPixels * pressSpring.Value);
        if (usesScale)
        {
            float width = rect.rect.width;
            float scale = width > 0f ? 1f + extra.x / width : 1f;
            rect.localScale = new Vector3(scale, scale, 1f);
            return;
        }

        // Growing by even amounts keeps a centred rect on the pixel grid.
        rect.sizeDelta = restSize + new Vector2(RoundToEven(extra.x), RoundToEven(extra.y));
        rect.anchoredPosition = restPosition + new Vector2(0f, Mathf.Round(liftPixels * selectSpring.Value));
    }

    private void UpdateFrame(float deltaTime)
    {
        if (selectionFrame == null) return;
        float target = 0f;
        if (isSelected)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin((Time.unscaledTime - selectedAt) * framePulseSpeed);
            target = Mathf.Lerp(frameMinAlpha, 1f, pulse);
        }
        SetFrameAlpha(Mathf.MoveTowards(frameAlpha, target, FrameFadeSpeed * deltaTime));
    }

    private void SetFrameAlpha(float alpha)
    {
        frameAlpha = alpha;
        if (selectionFrame == null) return;
        Color color = accentColor;
        color.a = alpha;
        selectionFrame.color = color;
    }

    // A whole-pixel hop reads as a pixel-art idle bounce rather than a smooth float.
    private void ApplyHop(float selectedSeconds)
    {
        if (hopTarget == null || !hasRest) return;
        float height = selectedSeconds > 0f ? Mathf.Round(Mathf.Abs(Mathf.Sin(selectedSeconds * hopSpeed)) * hopPixels) : 0f;
        hopTarget.anchoredPosition = hopRestPosition + new Vector2(0f, height);
    }

    private void SaveTextColors()
    {
        for (int i = 0; i < highlightTexts.Length; i++)
        {
            if (highlightTexts[i] != null) restTextColors[i] = highlightTexts[i].color;
        }
    }

    private void RestoreTextColors()
    {
        for (int i = 0; i < highlightTexts.Length; i++)
        {
            if (highlightTexts[i] != null) highlightTexts[i].color = restTextColors[i];
        }
    }

    private void SetTextColors(Color color)
    {
        foreach (TMP_Text text in highlightTexts)
        {
            if (text != null) text.color = color;
        }
    }

    private float RoundToEven(float value) => Mathf.Round(value * 0.5f) * 2f;
}
