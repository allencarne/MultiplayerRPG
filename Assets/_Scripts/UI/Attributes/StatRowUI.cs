using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One stat in the Attribute panel: its icon, its name in the stat's colour, its value with a
/// breakdown such as "4 (3 +1)", and a glowing + while there are attribute points to spend.
/// The - and the "+2" count appear beside it once points are assigned, so there's never an
/// unexplained gap. Hovering or selecting the row shows the stat tooltip.
/// </summary>
/// <remarks>
/// Looks come from the StatDefinition, so a new stat needs only a definition asset and a copy of
/// the row prefab pointing at it.
/// </remarks>
public class StatRowUI : ThemedElement, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, ITooltipSource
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
    [Tooltip("Pulses on the + while points are left to spend. Optional.")]
    [SerializeField] private GameObject plusGlow;

    [Header("Panel")]
    [SerializeField] private AttributePoints attributePoints;
    [Tooltip("The shared tooltip, placed beside this row so it never covers the -/+ buttons.")]
    [SerializeField] private TooltipPresenter presenter;

    private const float ValueGap = 2f;

    private readonly StatValueFormatter tooltipFormatter = new StatValueFormatter();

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

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!isReady) return;
        plusButton.onClick.AddListener(AddPoint);
        minusButton.onClick.AddListener(RemovePoint);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (!isReady) return;
        plusButton.onClick.RemoveListener(AddPoint);
        minusButton.onClick.RemoveListener(RemovePoint);
        isHovered = false;
        isSelected = false;
        UpdateTooltip();
    }

    protected override void ApplyTheme(UITheme theme)
    {
        tooltipFormatter.SetColors(theme.Keywords);
        if (isReady) ApplyDefinition();
    }

    public void Refresh(PlayerStats stats, StatValueFormatter formatter)
    {
        if (!isReady) return;
        if (Theme != null) formatter.SetColors(Theme.Keywords);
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
        if (Theme != null) nameText.color = StatColor;
    }

    private Color StatColor => Theme != null ? Theme.Keywords.GetStatColor(definition.Stat) : nameText.color;

    private void RefreshAllocation(StatValueFormatter formatter)
    {
        bool isShown = definition.CanSpendPoints && attributePoints != null && attributePoints.IsSpending;
        SetActive(allocationGroup.gameObject, isShown);
        if (!isShown)
        {
            SetValueRightInset(0f);
            return;
        }

        int pending = attributePoints.GetPending(definition.Stat);
        bool hasPending = pending > 0;
        bool canAdd = attributePoints.RemainingPoints > 0;

        if (!hasPending) MoveSelectionOffMinus(canAdd);
        SetActive(minusButton.gameObject, hasPending);
        SetActive(pendingText.gameObject, hasPending);
        if (hasPending) pendingText.text = formatter.FormatIncrease(pending);

        plusButton.interactable = canAdd;
        if (plusGlow != null) SetActive(plusGlow, canAdd);

        // The value makes room for only what's showing: the + alone, or the whole - +2 + group.
        RectTransform plusRect = (RectTransform)plusButton.transform;
        SetValueRightInset((hasPending ? allocationGroup.rect.width : plusRect.rect.width) + ValueGap);
    }

    private void SetValueRightInset(float inset)
    {
        Vector2 offsetMax = valueText.rectTransform.offsetMax;
        offsetMax.x = valueRestRight - inset;
        valueText.rectTransform.offsetMax = offsetMax;
    }

    // Hiding a selected button would leave a controller with nothing selected.
    private void MoveSelectionOffMinus(bool canAdd)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject != minusButton.gameObject) return;
        eventSystem.SetSelectedGameObject(canAdd ? plusButton.gameObject : gameObject);
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target.activeSelf != isActive) target.SetActive(isActive);
    }

    private void AddPoint() => attributePoints.AddPoint(definition);

    private void RemovePoint() => attributePoints.RemovePoint(definition);

    // Called on hover and on every refresh, so the numbers stay current while the tooltip shows.
    private void UpdateTooltip()
    {
        if (presenter == null) return;
        if (isHovered || isSelected) presenter.Show(this, (RectTransform)transform, TooltipAnchor.Target);
        else presenter.Hide(this);
    }

    /// <summary>What the stat does, where its value comes from, and what a point adds.</summary>
    public bool FillTooltip(TooltipContent content)
    {
        if (!isReady) return false;
        content.Title = definition.DisplayName;
        content.TitleColor = StatColor;
        content.Icon = definition.Icon;
        content.Body = FormatTooltipBody();
        if (definition.CanSpendPoints) content.Footer = tooltipFormatter.FormatPerPoint(definition.AmountPerPoint, GetPendingPoints());
        return true;
    }

    private string FormatTooltipBody()
    {
        string sources = tooltipFormatter.FormatBreakdown(breakdown, definition.ShowPercentModifiers);
        if (string.IsNullOrEmpty(definition.Description)) return sources;
        return string.IsNullOrEmpty(sources) ? definition.Description : definition.Description + "\n\n" + sources;
    }

    private int GetPendingPoints() => attributePoints != null ? attributePoints.GetPending(definition.Stat) : 0;

    private bool HasParts()
    {
        bool hasParts = definition != null && icon != null && nameText != null && valueText != null
            && allocationGroup != null && minusButton != null && plusButton != null && pendingText != null;
        if (!hasParts) Debug.LogError($"{name}: StatRowUI is missing its definition or one of its parts.", this);
        if (presenter == null) Debug.LogWarning($"{name}: StatRowUI has no TooltipPresenter, so it shows no tooltip.", this);
        return hasParts;
    }
}
