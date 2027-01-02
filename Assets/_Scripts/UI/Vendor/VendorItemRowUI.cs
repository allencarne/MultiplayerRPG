using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One item for sale in the vendor window: icon with rarity and quality, name, kind or requirement,
/// and price. Tells the panel when it's clicked, hovered or selected; the panel decides what happens.
/// </summary>
public class VendorItemRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [Tooltip("Tinted by the item's rarity, behind the icon.")]
    [SerializeField] private Image rarity;
    [Tooltip("Tinted by the item's quality, around the icon.")]
    [SerializeField] private Image qualityBorder;
    [SerializeField] private TMP_Text nameText;
    [Tooltip("The item's kind and level, or what stops the player using it.")]
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private TMP_Text priceText;
    [Tooltip("Fades the row when the player can't afford it.")]
    [SerializeField] private CanvasGroup fade;
    [Range(0f, 1f)]
    [SerializeField] private float rarityAlpha = 0.45f;
    [Range(0f, 1f)]
    [SerializeField] private float unaffordableAlpha = 0.6f;

    public event Action<VendorItemRowUI> Clicked;
    public event Action<VendorItemRowUI> Hovered;
    public event Action<VendorItemRowUI> Unhovered;

    public InventorySlotData Data { get; private set; }

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(HandleClick);
        else Debug.LogError($"{name}: VendorItemRowUI has no Button.", this);
        if (icon == null || nameText == null || priceText == null) Debug.LogError($"{name}: VendorItemRowUI is missing its icon, name or price text.", this);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(HandleClick);
    }

    private void OnDisable() => Unhovered?.Invoke(this);

    public void Show(InventorySlotData data, string price, UIItemPalette itemColors)
    {
        Data = data;
        Item item = data != null ? data.item : null;
        if (icon != null)
        {
            icon.sprite = item != null ? item.Icon : null;
            icon.enabled = icon.sprite != null;
        }
        if (nameText != null) nameText.text = item != null ? item.ITEM_NAME : string.Empty;
        if (priceText != null) priceText.text = price;
        ApplyItemColors(itemColors);
    }

    /// <summary>Rarity behind the icon and on the name, quality around it. Called again when the theme changes.</summary>
    public void ApplyItemColors(UIItemPalette itemColors)
    {
        bool hasItem = Data != null && Data.item != null;
        if (!hasItem || itemColors == null) return;
        Color rarityColor = itemColors.GetRarityColor(Data.rarity);
        if (nameText != null) nameText.color = rarityColor;
        if (qualityBorder != null) qualityBorder.color = itemColors.GetQualityColor(Data.quality);
        if (rarity == null) return;
        rarityColor.a = rarityAlpha;
        rarity.color = rarityColor;
    }

    public void SetDetail(string text, Color color)
    {
        if (detailText == null) return;
        detailText.text = text;
        detailText.color = color;
    }

    public void SetAffordable(bool canAfford, Color priceColor)
    {
        if (priceText != null) priceText.color = priceColor;
        if (fade != null) fade.alpha = canAfford ? 1f : unaffordableAlpha;
    }

    /// <summary>Tints the icon when the player can't use the item yet.</summary>
    public void SetUsable(bool canUse, Color unusableColor)
    {
        // White = no tint, so the icon shows as drawn.
        if (icon != null) icon.color = canUse ? Color.white : unusableColor;
    }

    public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke(this);
    public void OnPointerExit(PointerEventData eventData) => Unhovered?.Invoke(this);
    public void OnSelect(BaseEventData eventData) => Hovered?.Invoke(this);
    public void OnDeselect(BaseEventData eventData) => Unhovered?.Invoke(this);

    private void HandleClick() => Clicked?.Invoke(this);
}
