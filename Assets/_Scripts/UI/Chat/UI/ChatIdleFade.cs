using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Fades a chat window's background and controls (tabs, chat box, grip) out when it hasn't been used
/// for a while, leaving just the lines over the game, and back in when the pointer comes over it,
/// it's tapped, or the player types. Also sets how see-through the background is. The quest tracker
/// uses it too, for its section backgrounds, and wakes it when an entry changes.
/// </summary>
/// <remarks>
/// The background is faded through its CanvasRenderer, so it doesn't fight the ThemedImage that sets
/// its colour. The controls stay clickable while faded, so hovering them brings them back.
/// </remarks>
public class ChatIdleFade : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    private const float SpringFrequency = 4f;
    private const float SpringDamping = 1f;
    private const float SettledDistance = 0.001f;

    [SerializeField] private Graphic background;
    [Tooltip("More backgrounds faded with the first, such as each section of the quest tracker.")]
    [SerializeField] private Graphic[] moreBackgrounds = new Graphic[0];
    [Tooltip("Faded out with the background while idle.")]
    [SerializeField] private CanvasGroup[] controls = new CanvasGroup[0];
    [Tooltip("Typing in these keeps the window awake.")]
    [SerializeField] private TMP_InputField[] inputFields = new TMP_InputField[0];
    [Tooltip("While any of these is open (a menu, an editor), the window stays awake.")]
    [SerializeField] private GameObject[] keepAwakeWhileOpen = new GameObject[0];
    [Tooltip("Off for a panel the player opened on purpose, such as the mobile chat; it then only takes the opacity.")]
    [SerializeField] private bool canFade = true;

    private readonly UISpring spring = new UISpring();
    private float opacity = 1f;
    private bool isIdleFadeOn = true;
    private float idleDelay = 15f;
    private float lastActiveAt;
    private bool isHovered;

    private void OnEnable()
    {
        Wake();
        spring.Snap(1f);
        Apply(1f);
    }

    private void Update()
    {
        if (IsHeldAwake()) lastActiveAt = Time.unscaledTime;
        float target = canFade && isIdleFadeOn && Time.unscaledTime - lastActiveAt > idleDelay ? 0f : 1f;
        if (Mathf.Abs(spring.Value - target) < SettledDistance && !spring.IsMoving) return;
        spring.Step(target, SpringFrequency, SpringDamping, Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep));
        Apply(Mathf.Clamp01(spring.Value));
    }

    /// <summary>How see-through the background is when awake: 1 solid, 0 invisible.</summary>
    public void SetOpacity(float value)
    {
        opacity = Mathf.Clamp01(value);
        Apply(Mathf.Clamp01(spring.Value));
    }

    public void SetIdleFade(bool isOn, float delaySeconds)
    {
        isIdleFadeOn = isOn;
        idleDelay = Mathf.Max(1f, delaySeconds);
    }

    /// <summary>Shows the window fully and restarts the idle timer.</summary>
    public void Wake() => lastActiveAt = Time.unscaledTime;

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        Wake();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        Wake();
    }

    public void OnPointerDown(PointerEventData eventData) => Wake();

    private bool IsHeldAwake()
    {
        if (isHovered) return true;
        foreach (TMP_InputField field in inputFields)
        {
            if (field != null && field.isFocused) return true;
        }
        foreach (GameObject open in keepAwakeWhileOpen)
        {
            if (open != null && open.activeInHierarchy) return true;
        }
        return false;
    }

    private void Apply(float awake)
    {
        float alpha = opacity * awake;
        if (background != null) background.canvasRenderer.SetAlpha(alpha);
        foreach (Graphic extra in moreBackgrounds)
        {
            if (extra != null) extra.canvasRenderer.SetAlpha(alpha);
        }
        foreach (CanvasGroup group in controls)
        {
            if (group != null) group.alpha = awake;
        }
    }
}
