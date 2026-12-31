using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The upgrade window a refiner opens: who's upgrading, the chosen item with its quality steps, a row
/// per stat to stage points on, the cost against what the player has, and Reset / Upgrade. Each staged
/// point raises quality one step. The item stays in the player's bags and is changed in place.
/// </summary>
/// <remarks>
/// Coins, materials and items live on the player's own machine today (saved in PlayerPrefs), so
/// upgrading does too. Moving them to the server is a separate change.
/// </remarks>
public class UpgradeUI : ThemedElement
{
    private const string CoinIcon = "<sprite index=0>";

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

    [Header("Prices")]
    [SerializeField] private UpgradeCostTable costTable = new UpgradeCostTable();
    [Tooltip("The material each price tier uses, lowest tier first.")]
    [SerializeField] private Item[] materials = new Item[0];

    [Header("Look")]
    [SerializeField] private Color gainColor = new Color(0.5f, 0.84f, 0.5f);

    private readonly List<UpgradeStatRowUI> rows = new List<UpgradeStatRowUI>();
    private readonly List<int> staged = new List<int>();
    private UpgradeRules rules;

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);
    private Color warningColor = new Color(0.9f, 0.3f, 0.3f);
    private Color disabledColor = new Color(0.5f, 0.5f, 0.5f);

    private InventorySlotData selected;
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
    }

    protected override void ApplyTheme(UITheme uiTheme)
    {
        textColor = uiTheme.GetTextColor(UITextColorRole.Primary);
        quietColor = uiTheme.GetTextColor(UITextColorRole.Secondary);
        accentColor = uiTheme.GetTextColor(UITextColorRole.Accent);
        warningColor = uiTheme.GetTextColor(UITextColorRole.Warning);
        disabledColor = uiTheme.GetTextColor(UITextColorRole.Disabled);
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
    }

    /// <summary>Puts an item from the bags in the window. It stays in its bag slot.</summary>
    public void SelectItem(InventorySlot fromSlot)
    {
        InventorySlotData data = fromSlot != null ? fromSlot.slotData : null;
        if (data == null) return;
        if (!Rules.CanUpgrade(data.item) || data.item.ItemStatRules == null)
        {
            SetNotice("Only equipment can be upgraded.", warningColor);
            Refresh();
            return;
        }
        selected = data;
        notice = null;
        ResetStagedList();
        BuildRows();
        Refresh();
    }

    /// <summary>Empties the window. Called when it closes; the item never left the bags.</summary>
    public void CloseUpgradeUI()
    {
        selected = null;
        notice = null;
        staged.Clear();
        Refresh();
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

    /// <summary>The Upgrade button. Checks again, as the bags may have changed since points were staged.</summary>
    public void ApplyButton()
    {
        if (selected == null || inventory == null || playerStats == null) return;
        if (!IsInBags(selected))
        {
            Lose();
            return;
        }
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

        inventory.CoinSpent(cost.Coins);
        if (material != null && cost.Materials > 0) inventory.RemoveItemByID(material.ITEM_ID, cost.Materials);
        ItemQuality reached = ApplyToItem(steps);
        SaveItem();
        if (quest != null) quest.UpdateObjective(ObjectiveType.Complete, "Upgrade");

        ResetStagedList();
        SetNotice($"Upgraded to {reached}!", accentColor);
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

    // Changed in place, so it's saved in place: same slot, same save format.
    private void SaveItem()
    {
        int index = Array.IndexOf(inventory.items, selected);
        if (index < 0) return;
        if (inventory.Save != null) inventory.Save.SaveInventory(selected, index);
        else Debug.LogError($"{name}: Inventory has no PlayerSave, so the upgrade wasn't saved.", this);
        if (inventory.inventoryUI != null) inventory.inventoryUI.UpdateUI();
    }

    private void Lose()
    {
        selected = null;
        staged.Clear();
        SetNotice(Rules.GetMessage(UpgradeRefusal.ItemGone, 0, string.Empty), warningColor);
        Refresh();
    }

    private void Refresh()
    {
        if (selected != null && inventory != null && !IsInBags(selected))
        {
            Lose();
            return;
        }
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

    private void ShowEmpty()
    {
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
        Color rarityColor = item.GetRarityColor(selected.rarity);

        if (emptyHint != null) emptyHint.SetActive(false);
        if (itemIcon != null)
        {
            itemIcon.sprite = item.Icon;
            itemIcon.enabled = item.Icon != null;
        }
        if (itemRarity != null) itemRarity.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.45f);
        if (itemQuality != null) itemQuality.color = item.GetQualityColor((ItemQuality)target);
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
        string now = Colored((ItemQuality)current, item.GetQualityColor((ItemQuality)current));
        string text = $"{selected.rarity} - {now}";
        return target > current ? $"{text} > {Colored((ItemQuality)target, item.GetQualityColor((ItemQuality)target))}" : text;
    }

    private void ShowSteps(int current, int target)
    {
        for (int i = 0; i < qualitySteps.Length; i++)
        {
            Image step = qualitySteps[i];
            if (step == null) continue;
            if (i <= current) step.color = selected.item.GetQualityColor((ItemQuality)i);
            else if (i <= target) step.color = Faded(selected.item.GetQualityColor((ItemQuality)i));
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
        if (refusal == UpgradeRefusal.None) ShowMessage($"Ready to upgrade to {(ItemQuality)Mathf.Min((int)selected.quality + steps, Rules.MaxQuality)}.", accentColor);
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

    private bool IsInBags(InventorySlotData data) => Array.IndexOf(inventory.items, data) >= 0;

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

    private string Colored(ItemQuality quality, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{quality}</color>";
}
