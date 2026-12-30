using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Attribute panel's stat tooltip: icon, name, what the stat does, and where its value comes from.
/// One per panel, moved beside whichever row is hovered or selected.
/// </summary>
/// <remarks>
/// It sits beside the panel rather than over it, so it never covers the -/+ buttons. It flips to the
/// left side when the right side would go off screen.
/// It shows and hides by fading its CanvasGroup instead of SetActive, because rows hide it while the
/// panel itself is being disabled, and Unity refuses SetActive during that. The CanvasGroup must not
/// block raycasts, or the tooltip could steal the hover from the row and flicker.
/// </remarks>
[RequireComponent(typeof(CanvasGroup))]
public class StatTooltip : MonoBehaviour
{
    private const float Gap = 3f;
    private const float FadeSpeed = 12f;

    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text breakdownText;
    [SerializeField] private TMP_Text perPointText;

    private readonly StatValueFormatter formatter = new StatValueFormatter();
    private readonly Vector3[] corners = new Vector3[4];
    private RectTransform rect;
    private RectTransform parentRect;
    private CanvasGroup canvasGroup;
    private Canvas rootCanvas;
    private Object owner;

    private void Awake()
    {
        rect = (RectTransform)transform;
        parentRect = (RectTransform)transform.parent;
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;
        Canvas canvas = GetComponentInParent<Canvas>(true);
        rootCanvas = canvas != null ? canvas.rootCanvas : null;
    }

    private void OnDisable()
    {
        owner = null;
        canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        float target = owner != null ? 1f : 0f;
        if (canvasGroup.alpha != target) canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, FadeSpeed * Time.unscaledDeltaTime);
    }

    /// <param name="pendingPoints">Points assigned to this stat but not applied yet.</param>
    public void Show(Object requester, StatDefinition definition, StatBreakdown breakdown, int pendingPoints, RectTransform row)
    {
        owner = requester;

        icon.sprite = definition.Icon;
        nameText.text = definition.DisplayName;
        nameText.color = definition.Color;
        descriptionText.text = definition.Description;
        breakdownText.text = formatter.FormatBreakdown(breakdown, definition.ShowPercentModifiers);
        perPointText.gameObject.SetActive(definition.CanSpendPoints);
        if (definition.CanSpendPoints) perPointText.text = formatter.FormatPerPoint(definition.AmountPerPoint, pendingPoints);

        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        PlaceBeside(row);
    }

    /// <summary>Hides the tooltip only if this requester showed it, so moving between rows can't hide the new one.</summary>
    public void Hide(Object requester)
    {
        if (owner == requester) owner = null;
    }

    private void PlaceBeside(RectTransform row)
    {
        row.GetWorldCorners(corners);
        float top = parentRect.InverseTransformPoint(corners[1]).y - parentRect.rect.yMax;
        // Keep the tooltip's bottom level with the panel's bottom, so the lowest rows don't push it down.
        float lowestTop = Mathf.Min(rect.rect.height - parentRect.rect.height, 0f);
        float y = Mathf.Round(Mathf.Max(top, lowestTop));

        SetSide(true, y);
        if (IsPastScreenRight()) SetSide(false, y);
    }

    private void SetSide(bool right, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(right ? 1f : 0f, 1f);
        rect.pivot = new Vector2(right ? 0f : 1f, 1f);
        rect.anchoredPosition = new Vector2(right ? Gap : -Gap, y);
    }

    private bool IsPastScreenRight()
    {
        if (rootCanvas == null) return false;
        rect.GetWorldCorners(corners);
        Camera camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(camera, corners[2]).x > Screen.width;
    }
}
