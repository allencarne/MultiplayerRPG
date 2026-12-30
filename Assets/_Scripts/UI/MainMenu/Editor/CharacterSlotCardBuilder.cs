using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds one character slot: a wrapper that slides and fades in, holding a clickable card with the
/// name, a character preview, the level and class, and a delete button. When selected, the card
/// grows, lifts, outlines itself and the character hops.
/// </summary>
/// <remarks>
/// The entrance sits on the wrapper and the selection feedback on the card, because both would
/// otherwise move the same position.
/// </remarks>
public class CharacterSlotCardBuilder
{
    public const float CardWidth = 150f;
    public const float CardHeight = 226f;
    private const float InnerWidth = 134f;
    private const float PreviewHeight = 112f;
    private const int FigurePixelScale = 2;
    private const float FirstCardDelay = 0.12f;
    private const float CardDelayStep = 0.07f;

    private readonly CharacterSelectUIElements ui;
    private readonly UIPolishFactory polish;
    private readonly CharacterFigureCopier figureCopier;
    private readonly SerializedFieldWriter writer;

    public CharacterSlotCardBuilder(CharacterSelectUIElements ui, UIPolishFactory polish,
        CharacterFigureCopier figureCopier, SerializedFieldWriter writer)
    {
        this.ui = ui;
        this.polish = polish;
        this.figureCopier = figureCopier;
        this.writer = writer;
    }

    public CharacterSlotCardParts Build(Transform parent, int slot, float x, CharacterFigureSource figureSource)
    {
        GameObject wrapper = ui.Empty("Slot " + slot, parent);
        ui.Place(wrapper, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(CardWidth, CardHeight));
        polish.AddAppear(wrapper, new UIAppearSettings
        {
            Delay = FirstCardDelay + CardDelayStep * (slot - 1),
            Duration = 0.4f,
            FromOffset = new Vector2(0f, -16f)
        });

        GameObject card = ui.Kit(UIKitPrefabFactory.PanelName, wrapper.transform, "Card");
        ui.Stretch(card, 0f, 0f, 0f, 0f);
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
        ((RectTransform)figure.Root.transform).anchoredPosition = new Vector2(0f, -4f);

        GameObject stats = BuildStats(card.transform, top, slot);
        Button deleteButton = BuildDeleteButton(card.transform);

        polish.AddSelectionFeedback(card, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Size,
            GrowPixels = new Vector2(6f, 6f),
            LiftPixels = 3f,
            PressPixels = 4f,
            FrameOutset = 2f,
            HopTarget = (RectTransform)figure.Root.transform,
            HighlightTexts = new TMP_Text[] { nameText }
        });

        return new CharacterSlotCardParts(wrapper, selectButton, nameText, figure, deleteButton, stats);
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
        polish.AddAppear(stats, new UIAppearSettings { Duration = 0.25f });

        GameObject classText = ui.KitText(UIKitPrefabFactory.TextName, stats.transform, "Class",
            "Level: 1\nBeginner", TextAlignmentOptions.Center);
        ui.Stretch(classText, 0f, 0f, 0f, 0f);

        CharacterStatPreview preview = stats.AddComponent<CharacterStatPreview>();
        SerializedObject fields = new SerializedObject(preview);
        writer.SetInt(fields, "playerIndex", slot);
        writer.SetObject(fields, "statText", classText.GetComponent<TextMeshProUGUI>());
        fields.ApplyModifiedPropertiesWithoutUndo();
        return stats;
    }

    private Button BuildDeleteButton(Transform card)
    {
        GameObject delete = ui.Kit(UIKitPrefabFactory.ButtonName, card, "Delete Button");
        ui.Place(delete, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(70f, 14f));
        ui.SetButtonLabel(delete, "Delete");
        // Pops in when CharacterSelect shows it. Scale only: its selection feedback owns the position.
        polish.AddAppear(delete, new UIAppearSettings { Delay = 0.1f, Duration = 0.3f, FromScale = 0.6f });
        delete.SetActive(false); // CharacterSelect shows it only for slots that hold a character.
        return delete.GetComponent<Button>();
    }
}
