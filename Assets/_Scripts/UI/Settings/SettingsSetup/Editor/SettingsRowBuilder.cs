using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the settings page's row templates inside its Rows: a section title, and a row for each
/// kind of setting (slider, toggle, choice, key binding), each a label on the left and a kit control on
/// the right. All start hidden; the window copies them as pages need them.
/// </summary>
public class SettingsRowBuilder
{
    public const float RowHeight = 14f;
    private const float SectionHeight = 13f;
    private const float ControlArea = 104f;

    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly SettingsPanelShell shell;

    public SettingsRowBuilder(SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, SettingsPanelShell shell)
    {
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    public struct Templates
    {
        public TMP_Text Section;
        public SettingSliderRowUI Slider;
        public SettingToggleRowUI Toggle;
        public SettingChoiceRowUI Choice;
        public SettingKeyBindingRowUI KeyBinding;
    }

    public Templates Build(Transform rows)
    {
        Templates templates = new Templates
        {
            Section = BuildSection(rows),
            Slider = BuildSliderRow(rows),
            Toggle = BuildToggleRow(rows),
            Choice = BuildChoiceRow(rows),
            KeyBinding = BuildKeyBindingRow(rows),
        };
        templates.Section.gameObject.SetActive(false);
        templates.Slider.gameObject.SetActive(false);
        templates.Toggle.gameObject.SetActive(false);
        templates.Choice.gameObject.SetActive(false);
        templates.KeyBinding.gameObject.SetActive(false);
        return templates;
    }

    // A small accent title with a line under it.
    private TMP_Text BuildSection(Transform rows)
    {
        TMP_Text title = kit.Text(UIKitPrefabFactory.TextSmallName, rows, "Section", "Section", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.BottomLeft);
        title.margin = new Vector4(1f, 0f, 0f, 2f);
        kit.Record(title);
        shell.SetLayout(title.gameObject, SectionHeight);
        GameObject line = kit.Kit(UIKitPrefabFactory.DividerName, title.transform, "Line");
        RectTransform rect = (RectTransform)line.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = new Vector2(0f, 1f);
        return title;
    }

    private SettingSliderRowUI BuildSliderRow(Transform rows)
    {
        (GameObject row, TMP_Text label, SettingHoverTarget rowHover) = BuildRow(rows, "Slider Row");
        GameObject slider = kit.Kit(UIKitPrefabFactory.SliderName, row.transform, "Slider");
        kit.PlaceMiddleRight(slider.transform, 32f, 68f, 10f);
        // Colour set by code would be overwritten by the theme, so it stays the theme's secondary colour.
        TMP_Text value = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Value", "100%", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Right);
        kit.PlaceMiddleRight(value, 2f, 28f, RowHeight);

        SettingSliderRowUI view = row.AddComponent<SettingSliderRowUI>();
        SerializedObject fields = Fields(view, label, rowHover, slider);
        writer.SetObject(fields, "slider", slider.GetComponent<Slider>());
        writer.SetObject(fields, "valueText", value);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private SettingToggleRowUI BuildToggleRow(Transform rows)
    {
        (GameObject row, TMP_Text label, SettingHoverTarget rowHover) = BuildRow(rows, "Toggle Row");
        GameObject toggle = kit.Kit(UIKitPrefabFactory.ToggleName, row.transform, "Toggle");
        kit.PlaceMiddleRight(toggle.transform, 4f, 10f, 10f);

        SettingToggleRowUI view = row.AddComponent<SettingToggleRowUI>();
        SerializedObject fields = Fields(view, label, rowHover, toggle);
        writer.SetObject(fields, "toggle", toggle.GetComponent<Toggle>());
        writer.SetObject(fields, "punch", toggle.GetComponent<UIPunch>());
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private SettingChoiceRowUI BuildChoiceRow(Transform rows)
    {
        (GameObject row, TMP_Text label, SettingHoverTarget rowHover) = BuildRow(rows, "Choice Row");
        GameObject stepper = kit.Kit(UIKitPrefabFactory.StepperName, row.transform, "Stepper");
        kit.PlaceMiddleRight(stepper.transform, 2f, 96f, 12f);

        SettingChoiceRowUI view = row.AddComponent<SettingChoiceRowUI>();
        SerializedObject fields = Fields(view, label, rowHover, stepper);
        writer.SetObject(fields, "stepper", stepper.GetComponent<UIOptionStepper>());
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private SettingKeyBindingRowUI BuildKeyBindingRow(Transform rows)
    {
        (GameObject row, TMP_Text label, SettingHoverTarget rowHover) = BuildRow(rows, "Key Binding Row");
        GameObject button = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, "Binding Button");
        kit.PlaceMiddleRight(button.transform, 2f, 70f, 12f);
        shell.SetButtonLabel(button, "Key");

        SettingKeyBindingRowUI view = row.AddComponent<SettingKeyBindingRowUI>();
        SerializedObject fields = Fields(view, label, rowHover, button);
        writer.SetObject(fields, "bindingButton", button.GetComponent<Button>());
        writer.SetObject(fields, "bindingText", shell.Find<TMP_Text>(button.transform, "Label"));
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private (GameObject row, TMP_Text label, SettingHoverTarget hover) BuildRow(Transform rows, string objectName)
    {
        GameObject row = kit.Empty(objectName, rows);
        shell.SetLayout(row, RowHeight);
        // Invisible, so the mouse anywhere on the row shows its description.
        Image hitArea = row.AddComponent<Image>();
        hitArea.color = Color.clear;
        SettingHoverTarget hover = row.AddComponent<SettingHoverTarget>();

        TMP_Text label = kit.Text(UIKitPrefabFactory.TextName, row.transform, "Label", "Setting", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.Left);
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        kit.Record(label);
        kit.Stretch(label, 3f, ControlArea, 0f, 0f);
        return (row, label, hover);
    }

    // The row's label and hover targets: the row (mouse) and its control (controller selection).
    private SerializedObject Fields(SettingRowUI view, TMP_Text label, SettingHoverTarget rowHover, GameObject control)
    {
        SettingHoverTarget controlHover = control.AddComponent<SettingHoverTarget>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "labelText", label);
        writer.SetObjectArray(fields, "hoverTargets", new Object[] { rowHover, controlHover });
        return fields;
    }
}
