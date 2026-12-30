using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds one character slot card: a clickable panel with the name, a character preview,
/// the level and class, and a delete button.
/// </summary>
public class CharacterSlotCardBuilder
{
    public const float CardWidth = 150f;
    public const float CardHeight = 226f;
    private const float InnerWidth = 134f;
    private const float PreviewHeight = 112f;
    private const int FigurePixelScale = 2;

    private readonly CharacterSelectUIElements ui;
    private readonly CharacterFigureCopier figureCopier;
    private readonly SerializedFieldWriter writer;

    public CharacterSlotCardBuilder(CharacterSelectUIElements ui, CharacterFigureCopier figureCopier,
        SerializedFieldWriter writer)
    {
        this.ui = ui;
        this.figureCopier = figureCopier;
        this.writer = writer;
    }

    public CharacterSlotCardParts Build(Transform parent, int slot, float x, CharacterFigureSource figureSource)
    {
        GameObject card = ui.Kit(UIKitPrefabFactory.PanelName, parent, "Slot " + slot);
        ui.Place(card, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(CardWidth, CardHeight));
        Button selectButton = card.AddComponent<Button>();
        selectButton.targetGraphic = card.GetComponent<Image>();
        ui.AddThemedButton(selectButton, false);

        Vector2 top = new Vector2(0.5f, 1f);
        TextMeshProUGUI nameText = BuildName(card.transform, top);

        GameObject divider = ui.Kit(UIKitPrefabFactory.DividerName, card.transform, "Divider");
        ui.Place(divider, top, new Vector2(0f, -24f), new Vector2(InnerWidth, 1f));

        GameObject preview = ui.Kit(UIKitPrefabFactory.PanelInsetName, card.transform, "Preview");
        ui.Place(preview, top, new Vector2(0f, -30f), new Vector2(InnerWidth, PreviewHeight));
        CharacterFigureParts figure = figureCopier.Copy(figureSource, preview.transform, FigurePixelScale);
        ui.Place(figure.Root, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), figure.Root.GetComponent<RectTransform>().sizeDelta);

        GameObject stats = BuildStats(card.transform, top, slot);
        Button deleteButton = BuildDeleteButton(card.transform);

        return new CharacterSlotCardParts(card, selectButton, nameText, figure, deleteButton, stats);
    }

    private TextMeshProUGUI BuildName(Transform card, Vector2 top)
    {
        GameObject nameObject = ui.KitText(UIKitPrefabFactory.TextHeaderName, card, "Name", "Empty",
            TextAlignmentOptions.Center);
        ui.Place(nameObject, top, new Vector2(0f, -6f), new Vector2(InnerWidth + 4f, 16f));

        TextMeshProUGUI text = nameObject.GetComponent<TextMeshProUGUI>();
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        ui.Record(text);
        return text;
    }

    private GameObject BuildStats(Transform card, Vector2 top, int slot)
    {
        GameObject stats = ui.Empty("Stats", card);
        ui.Place(stats, top, new Vector2(0f, -148f), new Vector2(InnerWidth, 36f));

        GameObject classText = ui.KitText(UIKitPrefabFactory.TextName, stats.transform, "Class",
            "Level: 1\nBeginner", TextAlignmentOptions.Center);
        ui.Stretch(classText, 0f, 0f, 0f, 0f);

        CharacterStatPreview preview = stats.AddComponent<CharacterStatPreview>();
        SerializedObject fields = new SerializedObject(preview);
        fields.FindProperty("playerIndex").intValue = slot;
        writer.SetObject(fields, "statText", classText.GetComponent<TextMeshProUGUI>());
        fields.ApplyModifiedPropertiesWithoutUndo();
        return stats;
    }

    private Button BuildDeleteButton(Transform card)
    {
        GameObject delete = ui.Kit(UIKitPrefabFactory.ButtonName, card, "Delete Button");
        ui.Place(delete, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(70f, 14f));
        ui.SetButtonLabel(delete, "Delete");
        delete.SetActive(false); // CharacterSelect shows it only for slots that hold a character.
        return delete.GetComponent<Button>();
    }
}
