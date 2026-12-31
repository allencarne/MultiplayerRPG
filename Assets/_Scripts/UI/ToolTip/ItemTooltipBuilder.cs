using System.Text;
using UnityEngine;

/// <summary>
/// Fills a tooltip for an item: its name in its rarity colour, its rarity, quality and kind, its
/// stats and requirements, and its sell value.
/// </summary>
public class ItemTooltipBuilder
{
    // The coin sprite in the default TMP sprite asset, as the vendor and upgrade windows use.
    private const string CoinSprite = "<sprite index=0>";
    private const string Separator = " - ";

    private readonly RichTextTheme palette;
    private readonly Color warningColor;
    private readonly StringBuilder text = new StringBuilder();

    /// <param name="palette">Stat icons and colours.</param>
    /// <param name="warningColor">Unmet requirements, usually the UI theme's Warning colour.</param>
    public ItemTooltipBuilder(RichTextTheme palette, Color warningColor)
    {
        this.palette = palette;
        this.warningColor = warningColor;
    }

    /// <summary>Clears the content and fills it with this item. Add action hints afterwards.</summary>
    public void Fill(TooltipContent content, InventorySlotData data, TooltipViewer viewer)
    {
        content.Clear();
        if (data == null || data.item == null) return;
        Item item = data.item;
        Color rarityColor = GetRarityColor(item, data.rarity);

        content.Title = item.ITEM_NAME;
        content.TitleColor = rarityColor;
        content.Icon = item.Icon;
        content.IconBackground = rarityColor;
        content.Footer = item is Currency || item.SellValue <= 0 ? null : item.SellValue + CoinSprite;

        if (item is Equipment equipment) FillEquipment(content, data, equipment, viewer);
        else FillOther(content, item);
    }

    private void FillEquipment(TooltipContent content, InventorySlotData data, Equipment equipment, TooltipViewer viewer)
    {
        bool isUnderLevel = IsUnderLevel(equipment, viewer);
        bool isWrongClass = IsWrongClass(equipment, viewer);

        content.Subtitle = FormatSubtitle(data, equipment);
        content.IconBorder = GetQualityColor(equipment, data.quality);
        content.IconTint = isUnderLevel || isWrongClass ? warningColor : Color.white;

        text.Clear();
        if (data.modifiers != null)
        {
            foreach (StatModifier modifier in data.modifiers) text.AppendLine(FormatModifier(modifier));
        }
        if (text.Length > 0) text.AppendLine();

        AppendRequirement("Required Level: " + equipment.LevelRequirement, isUnderLevel);
        if (equipment.ClassRequirement != ClassRequirement.None)
        {
            AppendRequirement("Required Class: " + equipment.ClassRequirement, isWrongClass);
        }
        content.Body = text.ToString().TrimEnd();
    }

    private void FillOther(TooltipContent content, Item item)
    {
        content.Subtitle = item.ItemCategory.ToString();
        content.Body = string.IsNullOrEmpty(item.Description) ? null : item.Description.Trim();
    }

    // "Rare - Excellent - Sword", with rarity and quality in their own colours.
    private string FormatSubtitle(InventorySlotData data, Equipment equipment)
    {
        string kind = equipment is Weapon weapon ? weapon.weaponType.ToString() : equipment.equipmentType.ToString();
        string rarity = Colorize(data.rarity.ToString(), GetRarityColor(equipment, data.rarity));
        string quality = Colorize(data.quality.ToString(), GetQualityColor(equipment, data.quality));
        return rarity + Separator + quality + Separator + kind;
    }

    private string FormatModifier(StatModifier modifier)
    {
        if (palette != null) return palette.FormatModifier(modifier);
        bool isPercent = modifier.modType == ModType.Percent;
        float value = isPercent ? modifier.value * 100f : modifier.value;
        return $"{(value >= 0f ? "+" : "")}{value:0.##}{(isPercent ? "%" : "")} {modifier.statType}";
    }

    private void AppendRequirement(string line, bool isUnmet)
    {
        text.AppendLine(isUnmet ? Colorize(line, warningColor) : line);
    }

    // No stats yet (still loading) shows requirements as met rather than flashing them red.
    private bool IsUnderLevel(Equipment equipment, TooltipViewer viewer)
    {
        return viewer.HasStats && viewer.Level < equipment.LevelRequirement;
    }

    private bool IsWrongClass(Equipment equipment, TooltipViewer viewer)
    {
        if (!viewer.HasStats || equipment.ClassRequirement == ClassRequirement.None) return false;
        return equipment.ClassRequirement.ToString() != viewer.ClassName;
    }

    private Color GetRarityColor(Item item, ItemRarity rarity)
    {
        if (item.rarityInfo != null) return item.GetRarityColor(rarity);
        Debug.LogWarning($"{item.name}: Item has no ItemRarityInfo, so its tooltip uses white for rarity.", item);
        return Color.white;
    }

    private Color GetQualityColor(Item item, ItemQuality quality)
    {
        if (item.qualityInfo != null) return item.GetQualityColor(quality);
        Debug.LogWarning($"{item.name}: Item has no ItemQualityInfo, so its tooltip uses white for quality.", item);
        return Color.white;
    }

    private string Colorize(string value, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{value}</color>";
}
