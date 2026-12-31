using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the upgrade window's first stat row: stat name, current value, the value after
/// staged points, and small - and + kit buttons.
/// </summary>
public class UpgradeStatRowBuilder
{
    public const float RowHeight = 14f;
    private const float ButtonSize = 12f;

    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UpgradePanelShell shell;

    public UpgradeStatRowBuilder(SerializedFieldWriter writer, UIKitElements kit, UpgradePanelShell shell)
    {
        this.writer = writer;
        this.kit = kit;
        this.shell = shell;
    }

    public UpgradeStatRowUI Build(Transform rows)
    {
        GameObject row = kit.Empty("Stat Row", rows);
        shell.SetLayout(row, RowHeight);

        TMP_Text stat = AddText(row.transform, "Stat", "Stat", UITextColorRole.Secondary, TextAlignmentOptions.Left, true);
        kit.Stretch(stat, 2f, 124f, 0f, 0f);
        TMP_Text value = AddText(row.transform, "Value", "0", UITextColorRole.Primary, TextAlignmentOptions.Right, true);
        kit.PlaceMiddleRight(value, 80f, 38f, RowHeight);
        // Its colour is set by the panel (the gain colour), so the theme mustn't overwrite it.
        TMP_Text preview = AddText(row.transform, "Preview", string.Empty, UITextColorRole.Accent, TextAlignmentOptions.Left, false);
        kit.PlaceMiddleRight(preview, 30f, 48f, RowHeight);

        Button minus = AddButton(row.transform, "Minus Button", "-", 15f);
        Button plus = AddButton(row.transform, "Plus Button", "+", 1f);

        UpgradeStatRowUI view = row.AddComponent<UpgradeStatRowUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "statText", stat);
        writer.SetObject(fields, "valueText", value);
        writer.SetObject(fields, "previewText", preview);
        writer.SetObject(fields, "plusButton", plus);
        writer.SetObject(fields, "minusButton", minus);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private TMP_Text AddText(Transform parent, string objectName, string text, UITextColorRole color, TextAlignmentOptions alignment, bool applyColor)
    {
        TMP_Text label = kit.Text(UIKitPrefabFactory.TextName, parent, objectName, text, UITextStyleRole.Body, color, alignment);
        kit.ThemeText(label, UITextStyleRole.Body, color, applyColor);
        label.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(label);
        return label;
    }

    private Button AddButton(Transform parent, string objectName, string label, float rightInset)
    {
        GameObject button = kit.Kit(UIKitPrefabFactory.ButtonName, parent, objectName);
        kit.PlaceMiddleRight(button.transform, rightInset, ButtonSize, ButtonSize);
        shell.SetButtonLabel(button, label);
        return button.GetComponent<Button>();
    }
}
