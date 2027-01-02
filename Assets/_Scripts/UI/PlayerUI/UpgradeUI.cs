using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The upgrade window a refiner opens: who's upgrading, the chosen item with its quality steps, a row
/// per stat to stage points on, the cost against what the player has, and Reset / Upgrade. Each staged
/// point raises quality one step. The item is taken out of the bags while it's in the window and saved
/// as held, so it's given back on close, or recovered at the next refiner visit after a crash or disconnect.
/// </summary>
/// <remarks>
/// Coins, materials and items live on the player's own machine today (saved in PlayerPrefs), so
/// upgrading does too. Moving them to the server is a separate change.
/// </remarks>
public class UpgradeUI : ThemedElement
{
    private const string CoinIcon = "<sprite index=0>";
    private const string RemoveHint = "Remove";

    [SerializeField] PlayerStats playerStats;
    [SerializeField] Inventory inventory;
    [SerializeField] PlayerQuest quest;

    [Header("Refiner")]
    [SerializeField] private TMP_Text refinerNameText;
    [Tooltip("The refiner's role and level, under their name.")]
    [SerializeField] private TMP_Text refinerDetailText;
    [SerializeField] private NPCPortraitUI portrait;
    [Tooltip("The player's coins, on the right of the header.")]
    [SerializeField] private TMP_Text coinsText;

    [Header("Item")]
    [Tooltip("Tinted by the item's rarity, behind the icon.")]
    [SerializeField] private Image itemRarity;
    [SerializeField] private Image itemIcon;
    [Tooltip("Tinted by the quality the item will have.")]
    [SerializeField] private Image itemQuality;
    [Tooltip("'Drag equipment here', shown while the slot is empty.")]
    [SerializeField] private GameObject emptyHint;
    [SerializeField] private TMP_Text itemNameText;
    [Tooltip("Rarity and quality, with the quality it will reach.")]
    [SerializeField] private TMP_Text itemDetailText;
    [Tooltip("One per quality, lowest first.")]
    [SerializeField] private Image[] qualitySteps = new Image[0];
    [Tooltip("Punches the item when an upgrade lands.")]
    [SerializeField] private UIPunch itemPunch;

    [Header("Stats")]
    [Tooltip("The first stat row. More are copied from it, so it stays in the list.")]
    [SerializeField] private UpgradeStatRowUI rowTemplate;

    [Header("Cost")]
    [SerializeField] private GameObject costGroup;
    [SerializeField] private TMP_Text coinCostText;
    [SerializeField] private Image materialIcon;
    [SerializeField] private TMP_Text materialCostText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button upgradeButton;

    [Header("Tooltips and removing the item")]
    [Tooltip("Shows the tooltips.")]
    [SerializeField] private Player player;
    [Tooltip("The item slot. Clicking it (or pressing it on a controller) takes the item out.")]
    [SerializeField] private Button itemButton;
    [Tooltip("On the item slot: shows the item's tooltip, and a right-click takes the item out.")]
    [SerializeField] private UpgradeHoverTarget itemHover;
    [Tooltip("The small X by the item, shown while an item is in.")]
    [SerializeField] private Button removeButton;
    [SerializeField] private UpgradeHoverTarget coinHover;
    [Tooltip("The material icon and its have/need text.")]
    [SerializeField] private UpgradeHoverTarget[] materialHovers = new UpgradeHoverTarget[0];
    [Tooltip("The coin item, for the coin tooltip's icon.")]
    [SerializeField] private Item coinItem;

    [Header("Prices")]
    [SerializeField] private UpgradeCostTable costTable = new UpgradeCostTable();
    [Tooltip("The material each price tier uses, lowest tier first.")]
    [SerializeField] private Item[] materials = new Item[0];

    private readonly List<UpgradeStatRowUI> rows = new List<UpgradeStatRowUI>();
    private readonly List<int> staged = new List<int>();
    private UpgradeRules rules;

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);
    private Color warningColor = new Color(0.9f, 0.3f, 0.3f);
    private Color disabledColor = new Color(0.5f, 0.5f, 0.5f);
    private Color gainColor = new Color(0.5f, 0.84f, 0.5f);
    private UIItemPalette itemColors = new UIItemPalette();

    // The held item: out of the bags while it's in the window, and saved as held (PlayerSave.SaveUpgradeHold).
    private InventorySlotData selected;
    // The bag slot it came from, to put it back there if it's still free. -1 if recovered from the save.
    private int heldFromSlot = -1;
    // A result or refusal kept on screen until the player does something else.
    private string notice;
    private Color noticeColor;

    private UpgradeRules Rules => rules ??= new UpgradeRules(costTable);

    protected override void OnEnable()
    {
        base.OnEnable();
        if (inventory != null)
        {
            inventory.OnInventoryChanged.AddListener(Refresh);
            inventory.OnCoinsChanged.AddListener(Refresh);
        }
        else Debug.LogError($"{name}: UpgradeUI has no Inventory.", this);
        if (playerStats == null) Debug.LogError($"{name}: UpgradeUI has no PlayerStats.", this);
        if (resetButton != null) resetButton.onClick.AddListener(ResetStaged);
        if (upgradeButton != null) upgradeButton.onClick.AddListener(ApplyButton);
        HookItemControls(true);
        Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (inventory != null)
        {
            inventory.OnInventoryChanged.RemoveListener(Refresh);
            inventory.OnCoinsChanged.RemoveListener(Refresh);
        }
        if (resetButton != null) resetButton.onClick.RemoveListener(ResetStaged);
        if (upgradeButton != null) upgradeButton.onClick.RemoveListener(ApplyButton);
        HookItemControls(false);
    }

    private void HookItemControls(bool isHooked)
    {
        if (itemButton != null)
        {
            itemButton.onClick.RemoveListener(RemoveItem);
            if (isHooked) itemButton.onClick.AddListener(RemoveItem);
        }
        if (removeButton != null)
        {
            removeButton.onClick.RemoveListener(RemoveItem);
            if (isHooked) removeButton.onClick.AddListener(RemoveItem);
        }
        HookHover(itemHover, isHooked);
        HookHover(coinHover, isHooked);
        foreach (UpgradeHoverTarget target in materialHovers) HookHover(target, isHooked);
    }

    private void HookHover(UpgradeHoverTarget target, bool isHooked)
    {
        if (target == null) return;
        target.Hovered -= HandleHovered;
        target.Unhovered -= HandleUnhovered;
        target.RightClicked -= HandleRightClicked;
        if (!isHooked) return;
        target.Hovered += HandleHovered;
        target.Unhovered += HandleUnhovered;
        target.RightClicked += HandleRightClicked;
    }

    protected override void ApplyTheme(UITheme uiTheme)
    {
        textColor = uiTheme.GetTextColor(UITextColorRole.Primary);
        quietColor = uiTheme.GetTextColor(UITextColorRole.Secondary);
        accentColor = uiTheme.GetTextColor(UITextColorRole.Accent);
        warningColor = uiTheme.GetTextColor(UITextColorRole.Warning);
        disabledColor = uiTheme.GetTextColor(UITextColorRole.Disabled);
        gainColor = uiTheme.GetTextColor(UITextColorRole.Positive);
        itemColors = uiTheme.Items;
        Refresh();
    }

    /// <summary>Shows who's upgrading, like the dialogue and quest windows.</summary>
    public void ShowRefiner(NPC npc)
    {
        NPCData data = npc != null ? npc.Data : null;
        string npcName = data != null ? data.NPCName : string.Empty;
        if (refinerNameText != null) refinerNameText.text = data != null ? data.GetNameWithIcons() : npcName;
        if (refinerDetailText != null) refinerDetailText.text = data != null ? $"{data.GetRoleText()} - Lv {data.NPC_Level}" : string.Empty;
        if (portrait != null) portrait.Show(npc, npcName);
        RecoverHeldItem();
    }

    /// <summary>
    /// Takes an item out of the bags and holds it in the window. It's saved as held in the same save
    /// write that removes it from the bags, so a crash or lost connection can't lose it: the next
    /// refiner visit recovers it.
    /// </summary>
    public void SelectItem(InventorySlot fromSlot)
    {
        InventorySlotData data = fromSlot != null ? fromSlot.slotData : null;
        if (data == null || data == selected) return;
        if (!Rules.CanUpgrade(data.item) || data.item.ItemStatRules == null)
        {
            SetNotice("Only equipment can be upgraded.", warningColor);
            Refresh();
            return;
        }
        if (inventory == null || inventory.Save == null)
        {
            Debug.LogError($"{name}: UpgradeUI has no Inventory or PlayerSave, so it can't hold an item.", this);
            return;
        }

        InventorySlotData previous = selected;
        int slotIndex = fromSlot.slotIndex;
        selected = data;
        heldFromSlot = slotIndex;
        notice = null;
        ResetStagedList();
        BuildRows();
        if (previous != null) SwapIntoBags(previous, data, slotIndex);
        else TakeFromBags(data, slotIndex);
        Refresh();
    }

    /// <summary>Called when the window closes: gives the item back. If the bags are full it stays held and is recovered next visit.</summary>
    public void CloseUpgradeUI()
    {
        ReturnHeld();
        selected = null;
        heldFromSlot = -1;
        notice = null;
        staged.Clear();
        Refresh();
    }

    /// <summary>Takes the item out of the window and puts it back in the bags.</summary>
    public void RemoveItem()
    {
        if (selected == null) return;
        if (player != null) player.HideToolTip();
        if (ReturnHeld()) SetNotice("Put the item back in your bags.", quietColor);
        else SetNotice("Your bags are full. Make room to take the item back.", warningColor);
        Refresh();
    }

    // A normal quit gives the item back now rather than at the next refiner visit.
    private void OnApplicationQuit() => ReturnHeld();

    // The window is the only place the held item is: recover it if a crash or lost connection left it there.
    private void RecoverHeldItem()
    {
        if (selected != null || inventory == null || inventory.Save == null) return;
        InventorySlotData held = inventory.Save.LoadUpgradeHold();
        if (held == null) return;
        selected = held;
        heldFromSlot = -1;
        ResetStagedList();
        BuildRows();
        SetNotice($"Recovered your {held.item.ITEM_NAME} from your last visit.", accentColor);
        Refresh();
    }

    private void TakeFromBags(InventorySlotData data, int slotIndex)
    {
        // Not flushed yet: RemoveItemBySlot's save writes both at once.
        inventory.Save.SaveUpgradeHold(data, false);
        inventory.RemoveItemBySlot(slotIndex);
    }

    // Another item was already held: it takes the new one's place in the bags, so there's always room.
    private void SwapIntoBags(InventorySlotData previous, InventorySlotData data, int slotIndex)
    {
        inventory.items[slotIndex] = previous;
        inventory.Save.SaveInventory(previous, slotIndex, false);
        inventory.Save.SaveUpgradeHold(data);
        if (inventory.inventoryUI != null) inventory.inventoryUI.UpdateUI();
    }

    /// <returns>False if the bags are full, in which case the item stays held (and saved as held).</returns>
    private bool ReturnHeld()
    {
        if (selected == null) return true;
        if (inventory == null || inventory.Save == null) return false;
        int slot = heldFromSlot >= 0 && heldFromSlot < inventory.items.Length && inventory.items[heldFromSlot] == null
            ? heldFromSlot
            : Array.IndexOf(inventory.items, null);
        if (slot < 0) return false;

        // Straight back into a slot (its old one if it's free), not through AddItem, so it isn't auto-equipped.
        InventorySlotData returned = selected;
        inventory.items[slot] = returned;
        inventory.Save.SaveInventory(returned, slot, false);
        inventory.Save.SaveUpgradeHold(null);
        selected = null;
        heldFromSlot = -1;
        staged.Clear();
        if (inventory.inventoryUI != null) inventory.inventoryUI.UpdateUI();
        return true;
    }

    private void HandleHovered(UpgradeHoverTarget target)
    {
        if (player == null)
        {
            Debug.LogWarning($"{name}: UpgradeUI has no Player, so it can't show tooltips.", this);
            return;
        }
        if (target == itemHover) ShowItemTooltip();
        else if (target == coinHover) ShowCoinTooltip();
        else ShowMaterialTooltip();
    }

    private void HandleUnhovered(UpgradeHoverTarget target)
    {
        if (player != null) player.HideToolTip();
    }

    private void HandleRightClicked(UpgradeHoverTarget target)
    {
        if (target == itemHover) RemoveItem();
    }

    // The item as it is now: staged points aren't part of it until Upgrade is pressed.
    // Clicking the item (or right-clicking) puts it back in the bags.
    private void ShowItemTooltip()
    {
        if (selected != null) player.ShowToolTip(selected, new TooltipActionSet(new TooltipAction(TooltipControl.LeftClick, RemoveHint)));
    }

    private void ShowCoinTooltip()
    {
        int coins = playerStats != null ? Mathf.FloorToInt(playerStats.Coins) : 0;
        int cost = selected != null ? GetCost(StagedSteps).Coins : 0;
        string body = cost > 0 ? $"This upgrade costs {cost} coins.\nYou have {coins}." : $"You have {coins} coins.";
        player.ShowTextToolTip("Coins", body, coinItem != null ? coinItem.Icon : null);
    }

    private void ShowMaterialTooltip()
    {
        if (selected == null) return;
        Item material = GetMaterial(GetCost(StagedSteps));
        if (material != null) player.ShowToolTip(new InventorySlotData(material, 1, material.ItemRarity, material.ItemQuality));
    }

    public void IncreaseStat(int index)
    {
        if (selected == null || index < 0 || index >= staged.Count) return;
        if (StagedSteps >= Rules.GetStepsLeft(selected.quality)) return;
        staged[index]++;
        notice = null;
        Refresh();
    }

    public void DecreaseStat(int index)
    {
        if (selected == null || index < 0 || index >= staged.Count || staged[index] <= 0) return;
        staged[index]--;
        notice = null;
        Refresh();
    }

    public void ResetStaged()
    {
        ResetStagedList();
        notice = null;
        Refresh();
    }

    /// <summary>The Upgrade button. Checks again, as coins and materials may have changed since points were staged.</summary>
    public void ApplyButton()
    {
        if (selected == null || inventory == null || inventory.Save == null || playerStats == null) return;
        int steps = StagedSteps;
        UpgradeCost cost = GetCost(steps);
        Item material = GetMaterial(cost);
        UpgradeRefusal refusal = Rules.Check(selected.quality, steps, cost, playerStats.Coins, GetOwned(material));
        if (refusal != UpgradeRefusal.None || (cost.Materials > 0 && material == null))
        {
            SetNotice(GetMessage(refusal, cost, material), warningColor);
            Refresh();
            return;
        }

        // The upgraded item is written first; spending the coins then saves both at once.
        ItemQuality reached = ApplyToItem(steps);
        inventory.Save.SaveUpgradeHold(selected, false);
        inventory.CoinSpent(cost.Coins);
        if (material != null && cost.Materials > 0) inventory.RemoveItemByID(material.ITEM_ID, cost.Materials);
        if (quest != null) quest.UpdateObjective(ObjectiveType.Complete, "Upgrade");

        ResetStagedList();
        SetNotice($"Upgraded to {ColoredQuality((int)reached)}!", accentColor);
        if (itemPunch != null) itemPunch.Play();
        Refresh();
    }

    private int StagedSteps
    {
        get
        {
            int total = 0;
            for (int i = 0; i < staged.Count; i++) total += staged[i];
            return total;
        }
    }

    private ItemQuality ApplyToItem(int steps)
    {
        selected.quality = (ItemQuality)Mathf.Min((int)selected.quality + steps, Rules.MaxQuality);
        for (int i = 0; i < staged.Count && i < selected.modifiers.Count; i++)
        {
            StatModifier modifier = selected.modifiers[i];
            modifier.value = selected.item.ItemStatRules.AddBudget(modifier.statType, modifier.modType, modifier.value, staged[i]);
            selected.modifiers[i] = modifier;
        }
        return selected.quality;
    }

    private void Refresh()
    {
        ShowCoins();
        if (selected == null) ShowEmpty();
        else ShowItem();
    }

    private void ShowCoins()
    {
        if (coinsText == null || playerStats == null) return;
        coinsText.text = $"{Mathf.FloorToInt(playerStats.Coins)} {CoinIcon}";
        coinsText.color = accentColor;
    }

    private void ShowItemControls(bool hasItem)
    {
        if (removeButton != null && removeButton.gameObject.activeSelf != hasItem) removeButton.gameObject.SetActive(hasItem);
        if (itemButton != null) itemButton.interactable = hasItem;
    }

    private void ShowEmpty()
    {
        ShowItemControls(false);
        if (emptyHint != null) emptyHint.SetActive(true);
        if (itemIcon != null) itemIcon.enabled = false;
        if (itemRarity != null) itemRarity.color = Color.clear;
        if (itemQuality != null) itemQuality.color = Faded(disabledColor);
        if (itemNameText != null)
        {
            itemNameText.text = "No item";
            itemNameText.color = quietColor;
        }
        if (itemDetailText != null) itemDetailText.text = string.Empty;
        ShowSteps(-1, -1);
        HideRowsFrom(0);
        if (costGroup != null) costGroup.SetActive(false);
        if (resetButton != null) resetButton.interactable = false;
        ShowMessage(notice ?? Rules.GetMessage(UpgradeRefusal.NoItem, 0, string.Empty), notice != null ? noticeColor : quietColor);
    }

    private void ShowItem()
    {
        int steps = StagedSteps;
        int current = (int)selected.quality;
        int target = Mathf.Min(current + steps, Rules.MaxQuality);
        Item item = selected.item;
        Color rarityColor = itemColors.GetRarityColor(selected.rarity);

        ShowItemControls(true);
        if (emptyHint != null) emptyHint.SetActive(false);
        if (itemIcon != null)
        {
            itemIcon.sprite = item.Icon;
            itemIcon.enabled = item.Icon != null;
        }
        if (itemRarity != null) itemRarity.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.45f);
        if (itemQuality != null) itemQuality.color = itemColors.GetQualityColor((ItemQuality)target);
        if (itemNameText != null)
        {
            itemNameText.text = item.ITEM_NAME;
            itemNameText.color = rarityColor;
        }
        if (itemDetailText != null) itemDetailText.text = DescribeQuality(item, current, target);
        ShowSteps(current, target);
        ShowRows();
        ShowCost(steps);
    }

    private string DescribeQuality(Item item, int current, int target)
    {
        string now = Colored((ItemQuality)current, itemColors.GetQualityColor((ItemQuality)current));
        string text = $"{selected.rarity} - {now}";
        return target > current ? $"{text} > {Colored((ItemQuality)target, itemColors.GetQualityColor((ItemQuality)target))}" : text;
    }

    private void ShowSteps(int current, int target)
    {
        for (int i = 0; i < qualitySteps.Length; i++)
        {
            Image step = qualitySteps[i];
            if (step == null) continue;
            if (i <= current) step.color = itemColors.GetQualityColor((ItemQuality)i);
            else if (i <= target) step.color = Faded(itemColors.GetQualityColor((ItemQuality)i));
            else step.color = Faded(disabledColor);
        }
    }

    private void ShowRows()
    {
        bool canAddMore = StagedSteps < Rules.GetStepsLeft(selected.quality);
        int count = Mathf.Min(selected.modifiers.Count, staged.Count);
        for (int i = 0; i < count; i++)
        {
            UpgradeStatRowUI row = GetRow(i);
            if (row == null) return;
            StatModifier modifier = selected.modifiers[i];
            string preview = string.Empty;
            if (staged[i] > 0)
            {
                float value = selected.item.ItemStatRules.AddBudget(modifier.statType, modifier.modType, modifier.value, staged[i]);
                preview = $"> {Rules.FormatValue(modifier.modType, value)}";
            }
            row.Show(modifier.statType.ToString(), Rules.FormatValue(modifier.modType, modifier.value), preview, gainColor);
            row.SetButtons(canAddMore, staged[i] > 0);
        }
        HideRowsFrom(count);
    }

    private void ShowCost(int steps)
    {
        UpgradeCost cost = GetCost(steps);
        Item material = GetMaterial(cost);
        int owned = GetOwned(material);
        bool isStaged = steps > 0;
        if (costGroup != null) costGroup.SetActive(isStaged);
        if (resetButton != null) resetButton.interactable = isStaged;
        if (isStaged)
        {
            bool hasCoins = playerStats != null && playerStats.Coins >= cost.Coins;
            if (coinCostText != null)
            {
                coinCostText.text = $"{cost.Coins} {CoinIcon}";
                coinCostText.color = hasCoins ? textColor : warningColor;
            }
            if (materialIcon != null)
            {
                materialIcon.sprite = material != null ? material.Icon : null;
                materialIcon.enabled = materialIcon.sprite != null;
            }
            if (materialCostText != null)
            {
                materialCostText.text = $"{owned}/{cost.Materials}";
                materialCostText.color = owned >= cost.Materials ? textColor : warningColor;
            }
        }

        if (notice != null)
        {
            ShowMessage(notice, noticeColor);
            return;
        }
        UpgradeRefusal refusal = Rules.Check(selected.quality, steps, cost, playerStats != null ? playerStats.Coins : 0f, owned);
        if (refusal == UpgradeRefusal.None) ShowMessage($"Ready to upgrade to {ColoredQuality(Mathf.Min((int)selected.quality + steps, Rules.MaxQuality))}.", accentColor);
        else ShowMessage(GetMessage(refusal, cost, material), refusal == UpgradeRefusal.NothingStaged ? quietColor : warningColor);
    }

    private string GetMessage(UpgradeRefusal refusal, UpgradeCost cost, Item material)
    {
        if (refusal == UpgradeRefusal.None) return "No upgrade material is set for this item's tier.";
        int missing = Mathf.Max(0, cost.Materials - GetOwned(material));
        return Rules.GetMessage(refusal, missing, material != null ? material.ITEM_NAME : "material");
    }

    private UpgradeCost GetCost(int steps)
    {
        int level = selected.item is Equipment equipment ? equipment.LevelRequirement : 0;
        return Rules.GetCost(level, selected.quality, steps, materials != null ? materials.Length : 0);
    }

    private Item GetMaterial(UpgradeCost cost) => cost.MaterialIndex >= 0 && materials != null && cost.MaterialIndex < materials.Length ? materials[cost.MaterialIndex] : null;

    private int GetOwned(Item material) => material != null && inventory != null ? inventory.GetItemQuantity(material.ITEM_ID) : 0;

    private void ResetStagedList()
    {
        staged.Clear();
        int count = selected != null && selected.modifiers != null ? selected.modifiers.Count : 0;
        for (int i = 0; i < count; i++) staged.Add(0);
    }

    // Rows only change when a new item is chosen; their text updates on every Refresh.
    private void BuildRows()
    {
        for (int i = 0; i < staged.Count; i++) GetRow(i);
        HideRowsFrom(staged.Count);
    }

    private UpgradeStatRowUI GetRow(int index)
    {
        if (rows.Count == 0)
        {
            if (rowTemplate == null)
            {
                Debug.LogError($"{name}: UpgradeUI has no stat row template.", this);
                return null;
            }
            AddRow(rowTemplate);
        }
        while (rows.Count <= index) AddRow(Instantiate(rowTemplate, rowTemplate.transform.parent));
        UpgradeStatRowUI row = rows[index];
        if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
        return row;
    }

    private void AddRow(UpgradeStatRowUI row)
    {
        row.Index = rows.Count;
        row.PlusPressed += HandlePlus;
        row.MinusPressed += HandleMinus;
        rows.Add(row);
    }

    private void HideRowsFrom(int first)
    {
        for (int i = first; i < rows.Count; i++)
        {
            if (rows[i].gameObject.activeSelf) rows[i].gameObject.SetActive(false);
        }
    }

    private void HandlePlus(UpgradeStatRowUI row) => IncreaseStat(row.Index);
    private void HandleMinus(UpgradeStatRowUI row) => DecreaseStat(row.Index);

    private void SetNotice(string message, Color color)
    {
        notice = message;
        noticeColor = color;
    }

    private void ShowMessage(string message, Color color)
    {
        if (messageText == null) return;
        messageText.text = message;
        messageText.color = color;
    }

    private Color Faded(Color color) => new Color(color.r, color.g, color.b, 0.35f);

    // The quality's name in its own colour, as in the item's detail line.
    private string ColoredQuality(int quality) => Colored((ItemQuality)quality, itemColors.GetQualityColor((ItemQuality)quality));

    private string Colored(ItemQuality quality, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{quality}</color>";
}
