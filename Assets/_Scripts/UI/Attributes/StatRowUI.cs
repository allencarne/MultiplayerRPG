using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One stat in the Attribute panel: its icon, its name in the stat's colour, its value with a
/// breakdown such as "4 (3 +1)", and -/+ buttons while there are attribute points to spend.
/// Hovering or selecting the row shows the stat tooltip.
/// </summary>
/// <remarks>
/// Looks come from the StatDefinition, so a new stat needs only a definition asset and a copy of
/// the row prefab pointing at it.
/// </remarks>
public class StatRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private StatDefinition definition;

    [Header("Parts")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text valueText;
    [Tooltip("Holds the -/+ buttons and the pending amount. Shown only while there are points to spend.")]
    [SerializeField] private RectTransform allocationGroup;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private TMP_Text pendingText;

    [Header("Panel")]
    [SerializeField] private AttributePoints attributePoints;
    [SerializeField] private StatTooltip tooltip;

    private StatBreakdown breakdown;
    private float valueRestRight;
    private bool isHovered;
    private bool isSelected;
    private bool isReady;

    public StatDefinition Definition => definition;

    private void Awake()
    {
        isReady = HasParts();
        if (!isReady) return;
        valueRestRight = valueText.rectTransform.offsetMax.x;
        ApplyDefinition();
    }

    private void OnEnable()
    {
        if (!isReady) return;
        plusButton.onClick.AddListener(AddPoint);
        minusButton.onClick.AddListener(RemovePoint);
    }

    private void OnDisable()
    {
        if (!isReady) return;
        plusButton.onClick.RemoveListener(AddPoint);
        minusButton.onClick.RemoveListener(RemovePoint);
        isHovered = false;
        isSelected = false;
        UpdateTooltip();
    }

    public void Refresh(PlayerStats stats, StatValueFormatter formatter)
    {
        if (!isReady) return;
        breakdown = new StatBreakdown(stats, definition.Stat);
        valueText.text = formatter.FormatValue(breakdown, definition.ShowPercentModifiers);
        RefreshAllocation(formatter);
        UpdateTooltip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateTooltip();
    }

    // Moving onto the row's own -/+ buttons isn't leaving the row.
    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        isHovered = false;
        UpdateTooltip();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        UpdateTooltip();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        UpdateTooltip();
    }

    private void ApplyDefinition()
    {
        icon.sprite = definition.Icon;
        nameText.text = definition.DisplayName;
        nameText.color = definition.Color;
    }

    private void RefreshAllocation(StatValueFormatter formatter)
    {
        bool isShown = definition.CanSpendPoints && attributePoints != null && attributePoints.IsSpending;
        if (allocationGroup.gameObject.activeSelf != isShown) allocationGroup.gameObject.SetActive(isShown);

        // The value makes room for the buttons only while they're shown.
        Vector2 offsetMax = valueText.rectTransform.offsetMax;
        offsetMax.x = isShown ? valueRestRight - allocationGroup.rect.width : valueRestRight;
        valueText.rectTransform.offsetMax = offsetMax;
        if (!isShown) return;

        int pending = attributePoints.GetPending(definition.Stat);
        pendingText.text = pending > 0 ? formatter.FormatIncrease(pending * definition.AmountPerPoint) : string.Empty;
        minusButton.interactable = pending > 0;
        plusButton.interactable = attributePoints.RemainingPoints > 0;
    }

    private void AddPoint() => attributePoints.AddPoint(definition);

    private void RemovePoint() => attributePoints.RemovePoint(definition);

    private void UpdateTooltip()
    {
        if (tooltip == null) return;
        if (isHovered || isSelected) tooltip.Show(this, definition, breakdown, (RectTransform)transform);
        else tooltip.Hide(this);
    }

    private bool HasParts()
    {
        bool hasParts = definition != null && icon != null && nameText != null && valueText != null
            && allocationGroup != null && minusButton != null && plusButton != null && pendingText != null;
        if (!hasParts) Debug.LogError($"{name}: StatRowUI is missing its definition or one of its parts.", this);
        return hasParts;
    }
}
