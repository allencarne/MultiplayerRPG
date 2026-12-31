using System;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// One-time. Builds the new upgrade window inside the player prefab's "Upgrade Panel": a kit window whose
/// content is one column (refiner header with coins, item area with quality steps, stat rows, cost line,
/// message, Reset / Upgrade). Wires UpgradeUI and puts UpgradeSlot on the root, so a drop anywhere works.
/// </summary>
public class UpgradePanelBuilder
{
    private const float PortraitSize = 26f;
    private const float ItemSlotSize = 30f;
    private const float ButtonWidth = 52f;
    private const float ButtonHeight = 14f;
    private readonly Vector2 panelSize = new Vector2(212f, 232f);
    // Each portrait films its own copy of the preview rig, far from the world and from the others
    // (the quest window's and the vendor's).
    private readonly Vector3 portraitRigPosition = new Vector3(-10000f, -9200f, 0f);

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly UpgradePanelShell shell;

    public UpgradePanelBuilder(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, UpgradePanelShell shell)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    /// <param name="portraitSource">The quest window's portrait, copied for the refiner. May be null.</param>
    /// <param name="oldMaterials">The old UpgradeSlot's material list, moved onto UpgradeUI. May be empty.</param>
    /// <returns>The new UpgradeSlot and the close button (the controller's first selection).</returns>
    public (UpgradeSlot slot, GameObject firstSelected) Build(UpgradeUI panel, NPCPortraitUI portraitSource, Object[] oldMaterials, StringBuilder report)
    {
        (RectTransform content, TMP_Text _, Button close) = shell.Rebuild((RectTransform)panel.transform, panelSize, "Upgrade", report);
        shell.AddColumn(content.gameObject, 3f, new RectOffset(2, 2, 1, 2));

        HeaderParts header = BuildHeader(content, portraitSource, report);
        ItemParts item = BuildItemArea(content);
        Transform rows = BuildStatList(content);
        UpgradeStatRowUI firstRow = new UpgradeStatRowBuilder(writer, kit, shell).Build(rows);
        CostParts cost = BuildCost(content);
        TMP_Text message = BuildMessage(content);
        (Button reset, Button upgrade) = BuildButtons(content);

        SerializedObject fields = new SerializedObject(panel);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "refinerNameText", header.Name);
        writer.SetObject(fields, "refinerDetailText", header.Detail);
        writer.SetObject(fields, "portrait", header.Portrait);
        writer.SetObject(fields, "coinsText", header.Coins);
        writer.SetObject(fields, "itemRarity", item.Rarity);
        writer.SetObject(fields, "itemIcon", item.Icon);
        writer.SetObject(fields, "itemQuality", item.Quality);
        writer.SetObject(fields, "emptyHint", item.EmptyHint);
        writer.SetObject(fields, "itemNameText", item.Name);
        writer.SetObject(fields, "itemDetailText", item.Detail);
        writer.SetObject(fields, "itemPunch", item.Punch);
        writer.SetObject(fields, "rowTemplate", firstRow);
        writer.SetObject(fields, "costGroup", cost.Group);
        writer.SetObject(fields, "coinCostText", cost.Coins);
        writer.SetObject(fields, "materialIcon", cost.MaterialIcon);
        writer.SetObject(fields, "materialCostText", cost.Materials);
        writer.SetObject(fields, "messageText", message);
        writer.SetObject(fields, "resetButton", reset);
        writer.SetObject(fields, "upgradeButton", upgrade);
        SetArray(fields.FindProperty("qualitySteps"), item.Steps);
        CopyMaterials(fields, oldMaterials, report);
        fields.ApplyModifiedPropertiesWithoutUndo();

        // Hidden until an item is chosen; the panel shows the rows it uses.
        firstRow.gameObject.SetActive(false);
        UpgradeSlot slot = AddDropSlot(panel, report);
        report.AppendLine("Built the new upgrade window and wired UpgradeUI.");
        return (slot, close != null ? close.gameObject : null);
    }

    private struct HeaderParts
    {
        public TMP_Text Name;
        public TMP_Text Detail;
        public NPCPortraitUI Portrait;
        public TMP_Text Coins;
    }

    private HeaderParts BuildHeader(RectTransform content, NPCPortraitUI portraitSource, StringBuilder report)
    {
        GameObject header = kit.Empty("Refiner Header", content);
        shell.SetLayout(header, PortraitSize + 2f);
        NPCPortraitUI portrait = CopyPortrait(portraitSource, header.transform, report);
        float textLeft = portrait != null ? PortraitSize + 5f : 2f;

        TMP_Text refinerName = kit.Text(UIKitPrefabFactory.TextName, header.transform, "Refiner Name", "Refiner", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.BottomLeft);
        refinerName.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(refinerName, textLeft, 62f, 2f, 14f);
        TMP_Text detail = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Refiner Detail", "Refiner - Lv 1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopLeft);
        detail.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(detail, textLeft, 62f, 15f, 1f);

        TMP_Text coins = kit.Text(UIKitPrefabFactory.TextName, header.transform, "Coins", "0", UITextStyleRole.Body, UITextColorRole.Accent, TextAlignmentOptions.Right);
        kit.PlaceMiddleRight(coins, 2f, 58f, 12f);
        return new HeaderParts { Name = refinerName, Detail = detail, Portrait = portrait, Coins = coins };
    }

    private NPCPortraitUI CopyPortrait(NPCPortraitUI source, Transform parent, StringBuilder report)
    {
        if (source == null)
        {
            report.AppendLine("WARNING: found no portrait in the quest window to copy, so the upgrade window has none.");
            return null;
        }
        GameObject copy = Object.Instantiate(source.gameObject, parent);
        copy.name = "Portrait";
        kit.PlaceMiddleLeft(copy.transform, 1f, PortraitSize, PortraitSize);
        foreach (PlayerPreviewDisplay display in copy.GetComponentsInChildren<PlayerPreviewDisplay>(true))
        {
            SerializedObject displayFields = new SerializedObject(display);
            SerializedProperty position = displayFields.FindProperty("rigWorldPosition");
            if (position != null) position.vector3Value = portraitRigPosition;
            displayFields.ApplyModifiedPropertiesWithoutUndo();
        }
        report.AppendLine("Copied the quest window's portrait for the refiner, filmed by its own preview rig.");
        return copy.GetComponent<NPCPortraitUI>();
    }

    private struct ItemParts
    {
        public Image Rarity;
        public Image Icon;
        public Image Quality;
        public GameObject EmptyHint;
        public TMP_Text Name;
        public TMP_Text Detail;
        public Image[] Steps;
        public UIPunch Punch;
    }

    private ItemParts BuildItemArea(RectTransform content)
    {
        GameObject area = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Item Area");
        shell.SetLayout(area, ItemSlotSize + 8f);

        GameObject slot = kit.Kit(UIKitPrefabFactory.SlotName, area.transform, "Item Slot");
        kit.PlaceMiddleLeft(slot.transform, 4f, ItemSlotSize, ItemSlotSize);
        Image rarity = shell.AddImage(slot.transform, "Rarity", null, Color.clear, false);
        kit.Stretch(rarity.transform, 1f, 1f, 1f, 1f);
        rarity.transform.SetSiblingIndex(0);
        Transform iconTransform = slot.transform.Find("Icon");
        Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (icon != null)
        {
            icon.preserveAspect = true;
            icon.enabled = false;
            kit.Record(icon);
        }
        // The Divider sprite with its centre left out draws just a thin outline, tinted by quality.
        Image quality = shell.AddImage(slot.transform, "Quality", theme.GetImageStyle(UIImageRole.Divider).Sprite, Color.clear, false);
        quality.fillCenter = false;
        kit.Stretch(quality.transform, 0f, 0f, 0f, 0f);
        TMP_Text hint = kit.Text(UIKitPrefabFactory.TextSmallName, slot.transform, "Empty Hint", "Drop", UITextStyleRole.Small, UITextColorRole.Disabled, TextAlignmentOptions.Center);
        kit.Stretch(hint, 0f, 0f, 0f, 0f);
        UIPunch punch = polish.AddPunch(slot, null, UIPunchRole.Celebrate);

        float textLeft = ItemSlotSize + 10f;
        // Both coloured by the panel (rarity, quality tags), so the theme mustn't overwrite them.
        TMP_Text itemName = AddText(area.transform, "Item Name", "No item", UITextStyleRole.Body, UITextColorRole.Secondary, false);
        kit.Stretch(itemName, textLeft, 4f, 3f, 25f);
        TMP_Text detail = AddText(area.transform, "Item Detail", string.Empty, UITextStyleRole.Small, UITextColorRole.Secondary, true);
        kit.Stretch(detail, textLeft, 4f, 14f, 15f);
        detail.richText = true;

        return new ItemParts
        {
            Rarity = rarity,
            Icon = icon,
            Quality = quality,
            EmptyHint = hint.gameObject,
            Name = itemName,
            Detail = detail,
            Steps = BuildQualitySteps(area.transform, textLeft),
            Punch = punch,
        };
    }

    // One bar per quality, lowest first, along the bottom of the item area.
    private Image[] BuildQualitySteps(Transform area, float left)
    {
        GameObject strip = kit.Empty("Quality Steps", area);
        kit.Stretch(strip.transform, left, 6f, 27f, 6f);
        HorizontalLayoutGroup layout = strip.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 2f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        int count = Enum.GetValues(typeof(ItemQuality)).Length;
        Image[] steps = new Image[count];
        Color empty = shell.Disabled;
        empty.a = 0.35f;
        for (int i = 0; i < count; i++)
        {
            steps[i] = shell.AddImage(strip.transform, $"Step {i + 1}", null, empty, false);
        }
        return steps;
    }

    private Transform BuildStatList(RectTransform content)
    {
        GameObject list = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Stats");
        shell.SetLayout(list, 4f * UpgradeStatRowBuilder.RowHeight + 10f, 30f, 1f);
        GameObject rows = kit.Empty("Rows", list.transform);
        kit.Stretch(rows.transform, 3f, 3f, 3f, 3f);
        shell.AddColumn(rows, 1f, null);
        polish.AddStagger(rows, UICascadeRole.Rows);
        return rows.transform;
    }

    private struct CostParts
    {
        public GameObject Group;
        public TMP_Text Coins;
        public Image MaterialIcon;
        public TMP_Text Materials;
    }

    private CostParts BuildCost(RectTransform content)
    {
        GameObject group = kit.Empty("Cost", content);
        shell.SetLayout(group, 12f);
        TMP_Text label = AddText(group.transform, "Label", "Cost", UITextStyleRole.Small, UITextColorRole.Secondary, true);
        kit.PlaceMiddleLeft(label, 2f, 24f, 12f);
        // Both turn red when short, so the theme mustn't overwrite their colour.
        TMP_Text coins = AddText(group.transform, "Coin Cost", "0", UITextStyleRole.Body, UITextColorRole.Primary, false);
        kit.PlaceMiddleLeft(coins, 28f, 44f, 12f);
        Image icon = shell.AddImage(group.transform, "Material Icon", null, Color.white, false);
        icon.preserveAspect = true;
        kit.PlaceMiddleLeft(icon.transform, 76f, 11f, 11f);
        TMP_Text materials = AddText(group.transform, "Material Cost", "0/0", UITextStyleRole.Body, UITextColorRole.Primary, false);
        kit.PlaceMiddleLeft(materials, 90f, 50f, 12f);
        group.SetActive(false);
        return new CostParts { Group = group, Coins = coins, MaterialIcon = icon, Materials = materials };
    }

    private TMP_Text BuildMessage(RectTransform content)
    {
        TMP_Text message = AddText(content, "Message", string.Empty, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        shell.SetLayout(message.gameObject, 9f);
        return message;
    }

    private (Button reset, Button upgrade) BuildButtons(RectTransform content)
    {
        GameObject row = kit.Empty("Buttons", content);
        shell.SetLayout(row, ButtonHeight + 2f);
        GameObject upgrade = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, "Upgrade Button");
        kit.PlaceMiddleRight(upgrade.transform, 2f, ButtonWidth, ButtonHeight);
        shell.SetButtonLabel(upgrade, "Upgrade");
        GameObject reset = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, "Reset Button");
        kit.PlaceMiddleRight(reset.transform, ButtonWidth + 6f, ButtonWidth, ButtonHeight);
        shell.SetButtonLabel(reset, "Reset");
        return (reset.GetComponent<Button>(), upgrade.GetComponent<Button>());
    }

    private TMP_Text AddText(Transform parent, string objectName, string value, UITextStyleRole style, UITextColorRole color, bool applyColor)
    {
        string prefab = style == UITextStyleRole.Small ? UIKitPrefabFactory.TextSmallName : UIKitPrefabFactory.TextName;
        TMP_Text text = kit.Text(prefab, parent, objectName, value, style, color, TextAlignmentOptions.Left);
        kit.ThemeText(text, style, color, applyColor);
        text.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(text);
        return text;
    }

    private void CopyMaterials(SerializedObject fields, Object[] oldMaterials, StringBuilder report)
    {
        SerializedProperty materials = fields.FindProperty("materials");
        if (materials == null) return;
        SetArray(materials, oldMaterials);
        if (oldMaterials.Length == 0) report.AppendLine("WARNING: the old upgrade slot had no materials: set UpgradeUI's Materials by hand.");
        else report.AppendLine($"Moved the {oldMaterials.Length} upgrade materials onto UpgradeUI (prices are unchanged).");
    }

    private void SetArray(SerializedProperty array, Object[] values)
    {
        if (array == null) return;
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // On the root, so equipment dropped anywhere on the window is taken, as the vendor's selling works.
    private UpgradeSlot AddDropSlot(UpgradeUI panel, StringBuilder report)
    {
        UpgradeSlot slot = panel.gameObject.AddComponent<UpgradeSlot>();
        SerializedObject fields = new SerializedObject(slot);
        writer.SetObject(fields, "upgradeUI", panel);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Added UpgradeSlot to the window's root, so a drop anywhere on it works.");
        return slot;
    }
}
