using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Attribute migration. Builds the stat tooltip beside the panel:
/// icon and name, the description, a divider, the value breakdown and the per-point amount.
/// It grows to fit its text.
/// </summary>
public class StatTooltipBuilder
{
    public const string TooltipName = "Stat Tooltip";

    private const float Width = 124f;

    private readonly UIKitElements ui;
    private readonly SerializedFieldWriter writer;

    public StatTooltipBuilder(UIKitElements ui, SerializedFieldWriter writer)
    {
        this.ui = ui;
        this.writer = writer;
    }

    public StatTooltip Build(Transform panelRoot)
    {
        GameObject tooltip = ui.Kit(UIKitPrefabFactory.PanelName, panelRoot, TooltipName);
        ui.Place(tooltip.transform, new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(3f, 0f), new Vector2(Width, 40f));
        AddLayout(tooltip);

        Transform header = BuildHeader(tooltip.transform, out Image icon, out TMP_Text nameText);
        TMP_Text description = WrappingText(tooltip.transform, "Description", "What this stat does.", UITextColorRole.Primary);
        GameObject divider = ui.Kit(UIKitPrefabFactory.DividerName, tooltip.transform, "Divider");
        divider.AddComponent<LayoutElement>().preferredHeight = 1f;
        TMP_Text breakdown = WrappingText(tooltip.transform, "Breakdown", "Base<pos=48%>0", UITextColorRole.Secondary);
        TMP_Text perPoint = WrappingText(tooltip.transform, "Per Point", "+1 per point", UITextColorRole.Accent);
        header.SetAsFirstSibling();

        // Nothing in the tooltip may take the hover from the row underneath the pointer.
        foreach (Graphic graphic in tooltip.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;

        StatTooltip component = tooltip.AddComponent<StatTooltip>();
        CanvasGroup group = tooltip.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        SerializedObject fields = new SerializedObject(component);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "nameText", nameText);
        writer.SetObject(fields, "descriptionText", description);
        writer.SetObject(fields, "breakdownText", breakdown);
        writer.SetObject(fields, "perPointText", perPoint);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return component;
    }

    private void AddLayout(GameObject tooltip)
    {
        VerticalLayoutGroup layout = tooltip.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(5, 5, 4, 5);
        layout.spacing = 3f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = tooltip.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
    }

    private Transform BuildHeader(Transform tooltip, out Image icon, out TMP_Text nameText)
    {
        GameObject header = ui.Empty("Header", tooltip);
        LayoutElement size = header.AddComponent<LayoutElement>();
        size.minHeight = 10f;
        size.preferredHeight = 10f;

        icon = ui.Empty("Icon", header.transform).AddComponent<Image>();
        icon.preserveAspect = true;
        ui.PlaceMiddleLeft(icon, 0f, 8f, 8f);

        nameText = ui.Text(UIKitPrefabFactory.TextName, header.transform, "Name", "Stat",
            UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.MidlineLeft);
        ui.ThemeText(nameText, UITextStyleRole.Body, UITextColorRole.Primary, false); // The stat's colour, set at runtime.
        ui.Stretch(nameText, 11f, 0f, 0f, 0f);
        return header.transform;
    }

    private TMP_Text WrappingText(Transform parent, string objectName, string value, UITextColorRole colorRole)
    {
        TMP_Text text = ui.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value,
            UITextStyleRole.Small, colorRole, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        ui.Record(text);
        return text;
    }
}
