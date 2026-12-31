using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the vendor window's first item row: rarity-tinted slot with a quality outline,
/// name, kind or requirement, and price, as a selectable with the kit's selection feedback.
/// </summary>
public class VendorRowBuilder
{
    public const float RowHeight = 20f;
    private const float SlotSize = 18f;

    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly VendorPanelShell shell;

    public VendorRowBuilder(UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, VendorPanelShell shell)
    {
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    public VendorItemRowUI Build(Transform rows)
    {
        GameObject row = kit.Empty("Item Row", rows);
        shell.SetLayout(row, RowHeight);
        // Invisible, so the whole row takes clicks and hovers, not just its text.
        Image hitArea = row.AddComponent<Image>();
        hitArea.color = Color.clear;
        CanvasGroup fade = row.AddComponent<CanvasGroup>();

        (Image icon, Image rarity, Image quality) = BuildSlot(row.transform);
        TMP_Text nameText = AddText(row.transform, "Name", "Item name", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.Left);
        kit.Stretch(nameText, SlotSize + 6f, 52f, 1f, 9f);
        TMP_Text detailText = AddText(row.transform, "Detail", "Kind", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.Stretch(detailText, SlotSize + 6f, 52f, 11f, 0f);
        TMP_Text priceText = AddText(row.transform, "Price", "0", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.Right);
        kit.PlaceMiddleRight(priceText, 3f, 48f, 10f);

        Button button = row.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = hitArea;
        // Scale, not size: pooled rows move inside a layout group after they're made.
        polish.AddSelectionFeedback(row, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Scale,
            GrowPixels = new Vector2(2f, 1f),
            LiftPixels = 0f,
            PressPixels = 1f,
            FrameOutset = 0f,
        });

        VendorItemRowUI view = row.AddComponent<VendorItemRowUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "button", button);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "rarity", rarity);
        writer.SetObject(fields, "qualityBorder", quality);
        writer.SetObject(fields, "nameText", nameText);
        writer.SetObject(fields, "detailText", detailText);
        writer.SetObject(fields, "priceText", priceText);
        writer.SetObject(fields, "fade", fade);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private (Image icon, Image rarity, Image quality) BuildSlot(Transform row)
    {
        GameObject slot = kit.Kit(UIKitPrefabFactory.SlotName, row, "Slot");
        kit.PlaceMiddleLeft(slot.transform, 2f, SlotSize, SlotSize);
        Image frame = slot.GetComponent<Image>();
        frame.raycastTarget = false;
        kit.Record(frame);

        Image rarity = shell.AddImage(slot.transform, "Rarity", null, Color.clear, false);
        kit.Stretch(rarity.transform, 1f, 1f, 1f, 1f);
        rarity.transform.SetSiblingIndex(0);

        Transform iconTransform = slot.transform.Find("Icon");
        Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (icon != null)
        {
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            kit.Record(icon);
        }

        // The Divider sprite with its centre left out draws just a thin outline, tinted by quality.
        Image quality = shell.AddImage(slot.transform, "Quality", theme.GetImageStyle(UIImageRole.Divider).Sprite, Color.white, false);
        quality.fillCenter = false;
        kit.Stretch(quality.transform, 0f, 0f, 0f, 0f);
        return (icon, rarity, quality);
    }

    private TMP_Text AddText(Transform parent, string objectName, string value, UITextStyleRole style, UITextColorRole color, TextAlignmentOptions alignment)
    {
        string prefab = style == UITextStyleRole.Small ? UIKitPrefabFactory.TextSmallName : UIKitPrefabFactory.TextName;
        TMP_Text text = kit.Text(prefab, parent, objectName, value, style, color, alignment);
        // The row script sets these colours (rarity, warnings), so the theme mustn't overwrite them.
        kit.ThemeText(text, style, color, false);
        text.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(text);
        return text;
    }
}
