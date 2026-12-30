using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the new Dialogue panel inside the player prefab's "Dialogue Panel": a wide kit
/// window near the bottom of the screen with a portrait, a name plate, the typed-out line and a
/// Continue button.
/// </summary>
public class DialoguePanelBuilder
{
    private const float Width = 300f;
    private const float Height = 86f;
    private const float PortraitSize = 46f;
    private const float TextX = 52f;
    // Centred near the bottom of the 640x360 canvas, where dialogue boxes usually sit.
    private const float PositionY = -118f;

    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly MigratedPanelShell shell;

    public DialoguePanelBuilder(SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, MigratedPanelShell shell)
    {
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    public DialoguePanelUI Build(RectTransform panel, StringBuilder report)
    {
        MigratedPanelShell.Window window = shell.Rebuild(panel, new Vector2(Width, Height), new Vector2(0f, PositionY), "Dialogue", report);
        RectTransform content = window.Content;
        float contentWidth = Width - 8f;

        (Image portrait, TMP_Text initial) = BuildPortrait(content);
        TMP_Text page = kit.Text(UIKitPrefabFactory.TextSmallName, content, "Page", "1 / 1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Center);
        kit.PlaceTopLeft(page, 1f, PortraitSize + 5f, PortraitSize, 9f);

        TMP_Text detail = kit.Text(UIKitPrefabFactory.TextSmallName, content, "Detail", "Villager - Lv 1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(detail, TextX, 1f, 160f, 9f);

        (Button textButton, TMP_Text line) = BuildTextBox(content, contentWidth - TextX - 1f);

        GameObject next = kit.Kit(UIKitPrefabFactory.ButtonName, content, "Continue Button");
        kit.PlaceTopRight(next.transform, 1f, 50f, 58f, 13f);
        shell.SetButtonLabel(next, "Continue");

        DialoguePanelUI view = panel.gameObject.AddComponent<DialoguePanelUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "nameText", window.Title);
        writer.SetObject(fields, "detailText", detail);
        writer.SetObject(fields, "pageText", page);
        writer.SetObject(fields, "bodyText", line);
        writer.SetObject(fields, "portraitIcon", portrait);
        writer.SetObject(fields, "portraitInitial", initial);
        writer.SetObject(fields, "continueButton", next.GetComponent<Button>());
        writer.SetObject(fields, "continueLabel", shell.Find<TMP_Text>(next.transform, "Label"));
        writer.SetObject(fields, "textButton", textButton);
        writer.SetObject(fields, "closeButton", window.CloseButton);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine($"Built the new Dialogue panel ({Width}x{Height}, moved to the bottom of the screen) and added DialoguePanelUI.");
        return view;
    }

    private (Image portrait, TMP_Text initial) BuildPortrait(RectTransform content)
    {
        GameObject frame = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Portrait");
        kit.PlaceTopLeft(frame.transform, 1f, 1f, PortraitSize, PortraitSize);
        polish.AddAppear(frame, new UIAppearSettings { Delay = 0.08f, FromScale = 0.6f });

        Image portrait = shell.AddImage(frame.transform, "Portrait Image", null, Color.white, false);
        kit.Stretch(portrait.transform, 3f, 3f, 3f, 3f);
        portrait.preserveAspect = true;
        portrait.enabled = false;

        TMP_Text initial = kit.Text(UIKitPrefabFactory.TextTitleName, frame.transform, "Initial", "A", UITextStyleRole.Title, UITextColorRole.Accent, TextAlignmentOptions.Center);
        kit.Stretch(initial, 0f, 0f, 0f, 0f);
        return (portrait, initial);
    }

    // The box is a button, so clicking the text finishes the line or turns the page.
    private (Button button, TMP_Text line) BuildTextBox(RectTransform content, float width)
    {
        GameObject box = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Text Box");
        kit.PlaceTopLeft(box.transform, TextX, 11f, width, 36f);
        Image boxImage = box.GetComponent<Image>();
        if (boxImage != null)
        {
            boxImage.raycastTarget = true;
            kit.Record(boxImage);
        }

        Button button = shell.AddQuietButton(box, boxImage, false);
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        TMP_Text line = kit.Text(UIKitPrefabFactory.TextName, box.transform, "Line", "...", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        kit.Stretch(line, 4f, 4f, 3f, 3f);
        line.textWrappingMode = TextWrappingModes.Normal;
        kit.Record(line);
        return (button, line);
    }
}
