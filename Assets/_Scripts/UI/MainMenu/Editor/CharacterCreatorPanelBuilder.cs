using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the character creator: a dimmed full-screen overlay holding a kit window with three columns.
/// Left: skin colour, hair style, hair colour. Middle: name, preview, Randomize and Create.
/// Right: eye style, eye colour.
/// </summary>
public class CharacterCreatorPanelBuilder
{
    private const float WindowWidth = 608f;
    private const float WindowHeight = 336f;
    private const float ColumnWidth = 196f;
    private const float NameWidth = 150f;
    private const float PreviewHeight = 236f;
    private const int FigurePixelScale = 4;

    private readonly CharacterSelectUIElements ui;
    private readonly OptionsColumnBuilder columns;
    private readonly ThemedInputFieldBuilder inputs;
    private readonly CharacterFigureCopier figureCopier;

    public CharacterCreatorPanelBuilder(CharacterSelectUIElements ui, OptionsColumnBuilder columns,
        ThemedInputFieldBuilder inputs, CharacterFigureCopier figureCopier)
    {
        this.ui = ui;
        this.columns = columns;
        this.inputs = inputs;
        this.figureCopier = figureCopier;
    }

    public CharacterCreatorPanelParts Build(Transform parent, CharacterSelectSources sources)
    {
        CharacterCreatorPanelParts parts = new CharacterCreatorPanelParts();
        parts.Root = ui.Empty("Character Creator", parent);
        ui.Stretch(parts.Root, 0f, 0f, 0f, 0f);
        ui.AddPlainImage(parts.Root, new Color(0f, 0f, 0f, 0.6f), true); // Dims and blocks the slots behind it.

        Transform content = BuildWindow(parts);
        BuildOptionColumns(content, parts);
        BuildCentre(content, sources, parts);
        return parts;
    }

    private Transform BuildWindow(CharacterCreatorPanelParts parts)
    {
        GameObject window = ui.Kit(UIKitPrefabFactory.WindowName, parts.Root.transform, "Window");
        ui.Place(window, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
        ui.SetText(window.transform.Find("HeaderBar/Title").gameObject, "Create Your Character",
            TextAlignmentOptions.MidlineLeft);
        parts.CloseButton = window.transform.Find("CloseButton").GetComponent<Button>();
        return window.transform.Find("Content");
    }

    private void BuildOptionColumns(Transform content, CharacterCreatorPanelParts parts)
    {
        RectTransform[] left = columns.Build(content, "Appearance", 0f, ColumnWidth,
            new[] { "Skin Color", "Hair Style", "Hair Color" });
        parts.SkinColorOptions = left[0];
        parts.HairStyleOptions = left[1];
        parts.HairColorOptions = left[2];

        RectTransform[] right = columns.Build(content, "Eyes", 1f, ColumnWidth, new[] { "Eye Style", "Eye Color" });
        parts.EyeStyleOptions = right[0];
        parts.EyeColorOptions = right[1];
    }

    private void BuildCentre(Transform content, CharacterSelectSources sources, CharacterCreatorPanelParts parts)
    {
        GameObject centre = ui.Empty("Center", content);
        ui.Column(centre, 0.5f, ColumnWidth);
        Vector2 top = new Vector2(0.5f, 1f);
        Vector2 bottom = new Vector2(0.5f, 0f);

        GameObject nameHeader = ui.SectionHeader(centre.transform, "Name", 12f);
        ui.Place(nameHeader, top, Vector2.zero, new Vector2(NameWidth, 12f));
        parts.NameInput = inputs.Build(centre.transform, "NameInput", sources.NameInput);
        ui.Place(parts.NameInput.gameObject, top, new Vector2(0f, -15f), new Vector2(NameWidth, 16f));

        GameObject preview = ui.Kit(UIKitPrefabFactory.PanelInsetName, centre.transform, "Preview");
        ui.Place(preview, top, new Vector2(0f, -35f), new Vector2(ColumnWidth, PreviewHeight));
        parts.Figure = figureCopier.Copy(sources.CreatorFigure, preview.transform, FigurePixelScale);
        ((RectTransform)parts.Figure.Root.transform).anchoredPosition = new Vector2(0f, -13f);

        parts.Feedback = BuildFeedback(centre.transform, bottom);
        parts.RandomButton = BuildButton(centre.transform, "Random Button", "Randomize", new Vector2(-40f, 2f), bottom);
        parts.ContinueButton = BuildButton(centre.transform, "Continue Button", "Create", new Vector2(40f, 2f), bottom);
    }

    private TextMeshProUGUI BuildFeedback(Transform parent, Vector2 bottom)
    {
        GameObject feedback = ui.KitText(UIKitPrefabFactory.TextSmallName, parent, "Name Feedback", string.Empty,
            TextAlignmentOptions.Center);
        ui.Place(feedback, bottom, new Vector2(0f, 24f), new Vector2(ColumnWidth, 10f));
        TextMeshProUGUI text = feedback.GetComponent<TextMeshProUGUI>();
        // CharacterCreator colours this red or green, so the theme must not overwrite the colour.
        ui.ThemeText(text, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        return text;
    }

    private Button BuildButton(Transform parent, string objectName, string label, Vector2 position, Vector2 bottom)
    {
        GameObject button = ui.Kit(UIKitPrefabFactory.ButtonName, parent, objectName);
        ui.Place(button, bottom, position, new Vector2(76f, 16f));
        ui.SetButtonLabel(button, label);
        return button.GetComponent<Button>();
    }
}
