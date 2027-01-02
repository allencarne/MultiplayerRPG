using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The vendor window: who's selling, your coins, the items for sale with prices and requirements,
/// and a confirm card for buying or selling. Refusals (too few coins, full bags) show on the panel
/// instead of failing silently. Selling starts from the inventory: a drop on this panel, or Sell in an
/// item's tooltip or right-click menu.
/// </summary>
/// <remarks>
/// Coins and inventory live on the player's own machine today (saved in PlayerPrefs), so the shop does
/// too. Moving them to the server is a separate change.
/// </remarks>
public class VendorInfoPanel : ThemedElement
{
    private const string CoinIcon = "<sprite index=0>";
    private const string BuyHint = "Buy";

    [SerializeField] Player player;
    [SerializeField] PlayerStats playerStats;
    [SerializeField] Inventory inventory;

    [Header("Vendor")]
    [SerializeField] private TMP_Text vendorNameText;
    [Tooltip("The vendor's role and level, under their name.")]
    [SerializeField] private TMP_Text vendorDetailText;
    [SerializeField] private NPCPortraitUI portrait;
    [SerializeField] private TMP_Text coinsText;
    [Tooltip("Punches the coins when they change.")]
    [SerializeField] private UIPunch coinsPunch;

    [Header("Items")]
    [Tooltip("The first row. More are copied from it, so it stays in the list.")]
    [SerializeField] private VendorItemRowUI rowTemplate;
    [SerializeField] private ScrollRect itemScroll;
    [Tooltip("Refusals and results, such as 'Your bags are full'.")]
    [SerializeField] private TMP_Text messageText;

    [Header("Confirm")]
    [Tooltip("The confirm card and the dimmer behind it, shown together.")]
    [SerializeField] private GameObject confirmGroup;
    [SerializeField] private Image confirmIcon;
    [SerializeField] private TMP_Text confirmTitle;
    [SerializeField] private TMP_Text confirmDetail;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text confirmLabel;
    [SerializeField] private Button cancelButton;

    private readonly VendorRules rules = new VendorRules();
    private readonly List<VendorItemRowUI> rows = new List<VendorItemRowUI>();

    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);
    private Color warningColor = new Color(0.9f, 0.3f, 0.3f);
    private Color textColor = Color.white;
    private UIItemPalette itemColors = new UIItemPalette();

    private int rowCount;
    private float shownCoins = -1f;
    private VendorConfirmMode confirmMode;
    private InventorySlotData pendingPurchase;
    private Item pendingSaleItem;
    private int pendingSaleSlot;
    private int pendingSaleQuantity;
    private GameObject returnSelection;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (inventory != null) inventory.OnCoinsChanged.AddListener(HandleCoinsChanged);
        else Debug.LogError($"{name}: VendorInfoPanel has no Inventory.", this);
        if (playerStats != null) playerStats.PlayerLevel.OnValueChanged += HandleLevelChanged;
        else Debug.LogError($"{name}: VendorInfoPanel has no PlayerStats.", this);
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        if (cancelButton != null) cancelButton.onClick.AddListener(CancelConfirm);
        shownCoins = -1f;
        RefreshAll();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (inventory != null) inventory.OnCoinsChanged.RemoveListener(HandleCoinsChanged);
        if (playerStats != null) playerStats.PlayerLevel.OnValueChanged -= HandleLevelChanged;
        if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelConfirm);
        CloseConfirm();
        HideTooltip();
    }

    protected override void ApplyTheme(UITheme uiTheme)
    {
        textColor = uiTheme.GetTextColor(UITextColorRole.Primary);
        quietColor = uiTheme.GetTextColor(UITextColorRole.Secondary);
        accentColor = uiTheme.GetTextColor(UITextColorRole.Accent);
        warningColor = uiTheme.GetTextColor(UITextColorRole.Warning);
        itemColors = uiTheme.Items;
        RefreshAll();
    }

    /// <summary>Shows who's selling. Called before the items are added.</summary>
    public void ShowVendor(NPC npc)
    {
        NPCData data = npc != null ? npc.Data : null;
        string npcName = data != null ? data.NPCName : string.Empty;
        if (vendorNameText != null) vendorNameText.text = data != null ? data.GetNameWithIcons() : npcName;
        if (vendorDetailText != null) vendorDetailText.text = data != null ? $"{data.GetRoleText()} - Lv {data.NPC_Level}" : string.Empty;
        if (portrait != null) portrait.Show(npc, npcName);
        ShowMessage(string.Empty, quietColor);
        if (itemScroll != null) itemScroll.verticalNormalizedPosition = 1f;
    }

    public void CreateItem(InventorySlotData data)
    {
        if (data == null || data.item == null) return;
        VendorItemRowUI row = GetRow(rowCount);
        if (row == null) return;
        rowCount++;
        row.Show(data, $"{data.item.Cost} {CoinIcon}", itemColors);
        RefreshRow(row);
    }

    public void RemoveItems()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].gameObject.activeSelf) rows[i].gameObject.SetActive(false);
        }
        rowCount = 0;
        CloseConfirm();
        HideTooltip();
    }

    public void PurchaseAttempt(InventorySlotData data)
    {
        if (IsConfirming || data == null || data.item == null) return;
        VendorRefusal refusal = CheckBuy(data.item.Cost);
        if (refusal != VendorRefusal.None)
        {
            ShowBuyRefusal(refusal, data.item);
            return;
        }
        pendingPurchase = data;
        float coinsLeft = playerStats.Coins - data.item.Cost;
        OpenConfirm(VendorConfirmMode.Buy, data.item, $"Buy {ColoredName(data)}?",
            $"{data.item.Cost} {CoinIcon}  -  {Mathf.FloorToInt(coinsLeft)} left", "Buy");
    }

    /// <summary>Asks to sell the whole stack in that inventory slot.</summary>
    public void SellAttempt(InventorySlot fromSlot, Item item)
    {
        if (IsConfirming || fromSlot == null || fromSlot.slotData == null || item == null) return;
        InventorySlotData data = fromSlot.slotData;
        pendingSaleItem = item;
        pendingSaleSlot = fromSlot.slotIndex;
        pendingSaleQuantity = data.quantity;
        string amount = data.quantity > 1 ? $"{data.quantity} x " : string.Empty;
        OpenConfirm(VendorConfirmMode.Sell, item, $"Sell {amount}{ColoredName(data)}?",
            $"+{rules.GetSaleValue(item.SellValue, data.quantity)} {CoinIcon}", "Sell");
    }

    /// <summary>The confirm card's Buy or Sell button. Checks again, as things may have changed since it opened.</summary>
    public void Confirm()
    {
        VendorConfirmMode mode = confirmMode;
        if (mode == VendorConfirmMode.Buy) FinishPurchase();
        else if (mode == VendorConfirmMode.Sell) FinishSale();
        CloseConfirm();
    }

    public void CancelConfirm() => CloseConfirm();

    private bool IsConfirming => confirmMode != VendorConfirmMode.None;

    private VendorRefusal CheckBuy(int cost)
    {
        if (playerStats == null || inventory == null) return VendorRefusal.NotEnoughCoins;
        return rules.CheckBuy(cost, playerStats.Coins, inventory.GetFreeSlotCount());
    }

    private void FinishPurchase()
    {
        InventorySlotData data = pendingPurchase;
        if (data == null) return;
        VendorRefusal refusal = CheckBuy(data.item.Cost);
        if (refusal != VendorRefusal.None)
        {
            ShowBuyRefusal(refusal, data.item);
            return;
        }
        // A fresh copy, so buying the same row twice never shares one stack's data.
        InventorySlotData bought = new InventorySlotData(data.item, data.quantity, data.rarity, data.quality, data.modifiers != null ? new List<StatModifier>(data.modifiers) : null);
        inventory.CoinSpent(data.item.Cost);
        inventory.AddItem(bought);
        ShowMessage($"Bought {data.item.ITEM_NAME}.", accentColor);
    }

    // A full bag also goes to chat, where it's still readable after the vendor closes.
    private void ShowBuyRefusal(VendorRefusal refusal, Item item)
    {
        ShowMessage(rules.GetMessage(refusal), warningColor);
        if (refusal == VendorRefusal.BagsFull && inventory != null) inventory.ReportProblem($"Can't buy {item.ITEM_NAME}: your bags are full.");
    }

    private void FinishSale()
    {
        if (inventory == null || pendingSaleItem == null) return;
        InventorySlotData current = pendingSaleSlot >= 0 && pendingSaleSlot < inventory.items.Length ? inventory.items[pendingSaleSlot] : null;
        VendorRefusal refusal = rules.CheckSell(current, pendingSaleItem, pendingSaleQuantity);
        if (refusal != VendorRefusal.None)
        {
            ShowMessage(rules.GetMessage(refusal), warningColor);
            return;
        }
        int value = rules.GetSaleValue(pendingSaleItem.SellValue, pendingSaleQuantity);
        string itemName = pendingSaleItem.ITEM_NAME;
        inventory.CoinCollected(value);
        inventory.RemoveItemBySlot(pendingSaleSlot, pendingSaleQuantity);
        ShowMessage($"Sold {itemName} for {value} {CoinIcon}.", accentColor);
    }

    private void OpenConfirm(VendorConfirmMode mode, Item item, string title, string detail, string label)
    {
        if (confirmGroup == null)
        {
            Debug.LogError($"{name}: VendorInfoPanel has no confirm card.", this);
            return;
        }
        confirmMode = mode;
        HideTooltip();
        if (confirmIcon != null)
        {
            confirmIcon.sprite = item.Icon;
            confirmIcon.enabled = item.Icon != null;
        }
        if (confirmTitle != null) confirmTitle.text = title;
        if (confirmDetail != null) confirmDetail.text = detail;
        if (confirmLabel != null) confirmLabel.text = label;
        EventSystem events = EventSystem.current;
        returnSelection = events != null ? events.currentSelectedGameObject : null;
        confirmGroup.SetActive(true);
        if (events != null && confirmButton != null) events.SetSelectedGameObject(confirmButton.gameObject);
    }

    private void CloseConfirm()
    {
        bool wasOpen = IsConfirming;
        confirmMode = VendorConfirmMode.None;
        pendingPurchase = null;
        pendingSaleItem = null;
        if (confirmGroup != null && confirmGroup.activeSelf) confirmGroup.SetActive(false);
        if (!wasOpen) return;
        // Back to the row a controller was on, so the player doesn't lose their place.
        EventSystem events = EventSystem.current;
        if (events != null && returnSelection != null && returnSelection.activeInHierarchy) events.SetSelectedGameObject(returnSelection);
        returnSelection = null;
    }

    private void RefreshAll()
    {
        RefreshCoins();
        for (int i = 0; i < rowCount && i < rows.Count; i++) RefreshRow(rows[i]);
    }

    private void RefreshRow(VendorItemRowUI row)
    {
        InventorySlotData data = row.Data;
        if (data == null || data.item == null || playerStats == null) return;
        row.ApplyItemColors(itemColors);
        string requirement = rules.GetRequirement(data.item, playerStats.PlayerLevel.Value, playerStats.playerClass.ToString());
        row.SetDetail(requirement ?? rules.GetKind(data.item), requirement != null ? warningColor : quietColor);
        row.SetUsable(requirement == null, warningColor);
        bool canAfford = rules.CanAfford(data.item.Cost, playerStats.Coins);
        row.SetAffordable(canAfford, canAfford ? textColor : warningColor);
    }

    private void RefreshCoins()
    {
        if (coinsText == null || playerStats == null) return;
        float coins = playerStats.Coins;
        if (Mathf.Approximately(coins, shownCoins)) return;
        bool isChange = shownCoins >= 0f;
        shownCoins = coins;
        coinsText.text = $"{Mathf.FloorToInt(coins)} {CoinIcon}";
        if (isChange && coinsPunch != null) coinsPunch.Play();
    }

    private void HandleCoinsChanged() => RefreshAll();

    private void HandleLevelChanged(int oldValue, int newValue) => RefreshAll();

    private void ShowMessage(string message, Color color)
    {
        if (messageText == null) return;
        messageText.text = message;
        messageText.color = color;
    }

    private string ColoredName(InventorySlotData data)
    {
        Color color = itemColors.GetRarityColor(data.rarity);
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{data.item.ITEM_NAME}</color>";
    }

    private void ShowTooltip(VendorItemRowUI row)
    {
        if (player != null && row.Data != null && !IsConfirming) player.ShowToolTip(row.Data, GetBuyHint(row.Data));
    }

    // No hint when it's too dear: the price is already red, and a click would only refuse.
    private TooltipActionSet GetBuyHint(InventorySlotData data)
    {
        if (playerStats == null || !rules.CanAfford(data.item.Cost, playerStats.Coins)) return default;
        return new TooltipActionSet(new TooltipAction(TooltipControl.LeftClick, BuyHint));
    }

    private void HideTooltip(VendorItemRowUI row) => HideTooltip();

    private void HideTooltip()
    {
        if (player != null) player.HideToolTip();
    }

    private void HandleRowClicked(VendorItemRowUI row) => PurchaseAttempt(row.Data);

    private VendorItemRowUI GetRow(int index)
    {
        if (rows.Count == 0)
        {
            if (rowTemplate == null)
            {
                Debug.LogError($"{name}: VendorInfoPanel has no row template.", this);
                return null;
            }
            AddRow(rowTemplate);
        }
        while (rows.Count <= index) AddRow(Instantiate(rowTemplate, rowTemplate.transform.parent));
        VendorItemRowUI row = rows[index];
        if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
        return row;
    }

    private void AddRow(VendorItemRowUI row)
    {
        row.Clicked += HandleRowClicked;
        row.Hovered += ShowTooltip;
        row.Unhovered += HideTooltip;
        rows.Add(row);
    }
}
