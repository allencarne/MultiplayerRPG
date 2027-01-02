using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One reward or starter item in the Quest Info panel. Holds either an item (shown with the item
/// tooltip) or an amount such as gold or EXP (shown with a text tooltip), and tells the panel when
/// it's hovered or selected so the panel can show the right tooltip.
/// </summary>
public class QuestRewardSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image icon;
    [Tooltip("Tinted by the item's rarity. Hidden for gold and EXP.")]
    [SerializeField] private Image rarity;
    [SerializeField] private TMP_Text amount;
    [Range(0f, 1f)]
    [SerializeField] private float rarityAlpha = 0.45f;

    public event Action<QuestRewardSlotUI> Hovered;
    public event Action<QuestRewardSlotUI> Unhovered;

    /// <summary>The item this slot shows, or null for gold and EXP.</summary>
    public InventorySlotData ItemData { get; private set; }
    public string Title { get; private set; }
    public string Body { get; private set; }
    public Sprite IconSprite => icon != null ? icon.sprite : null;

    private void Awake()
    {
        if (icon == null) Debug.LogError($"{name}: QuestRewardSlotUI is missing its icon.", this);
    }

    private void OnDisable() => Unhovered?.Invoke(this);

    /// <param name="itemColors">Rarity colours from the panel's UI theme.</param>
    public void ShowItem(InventorySlotData data, UIItemPalette itemColors)
    {
        ItemData = data;
        Title = null;
        Body = null;
        Item item = data != null ? data.item : null;
        SetIcon(item != null ? item.Icon : null);
        bool hasRarity = item != null && itemColors != null;
        SetRarity(hasRarity, hasRarity ? itemColors.GetRarityColor(data.rarity) : Color.clear);
        SetAmount(data != null ? data.quantity : 0, false);
    }

    public void ShowAmount(Sprite sprite, int value, string title, string body)
    {
        ItemData = null;
        Title = title;
        Body = body;
        SetIcon(sprite);
        SetRarity(false, Color.clear);
        SetAmount(value, true);
    }

    /// <summary>Updates the text tooltip, for values that change while the panel is open (such as EXP).</summary>
    public void SetBody(string body) => Body = body;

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

    private void SetIcon(Sprite sprite)
    {
        if (icon == null) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
        icon.color = Color.white;
    }

    private void SetRarity(bool isShown, Color color)
    {
        if (rarity == null) return;
        rarity.enabled = isShown;
        color.a = rarityAlpha;
        rarity.color = color;
    }

    // Item stacks of one show no number, like the inventory; gold and EXP always show theirs.
    private void SetAmount(int value, bool showsOne)
    {
        if (amount == null) return;
        bool isShown = value > 1 || (showsOne && value == 1);
        if (amount.gameObject.activeSelf != isShown) amount.gameObject.SetActive(isShown);
        if (isShown) amount.text = value.ToString();
    }
}
