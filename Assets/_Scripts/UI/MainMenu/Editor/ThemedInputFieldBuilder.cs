using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds a TMP input field styled by the theme. The UI kit has no input field prefab yet,
/// so this builds one in place. Its text rules (length limit, allowed characters) are copied
/// from the field it replaces, so name validation behaves exactly as before.
/// </summary>
public class ThemedInputFieldBuilder
{
    private const string DefaultPlaceholder = "Enter a name...";
    private const float SelectionAlpha = 0.4f;

    private readonly CharacterSelectUIElements ui;

    public ThemedInputFieldBuilder(CharacterSelectUIElements ui) => this.ui = ui;

    public TMP_InputField Build(Transform parent, string objectName, TMP_InputField copyRulesFrom)
    {
        GameObject root = ui.Empty(objectName, parent);
        Image background = ui.AddThemedImage(root, UIImageRole.PanelInset);

        GameObject textArea = ui.Empty("Text Area", root.transform);
        ui.Stretch(textArea, 3f, 3f, 1f, 1f);
        textArea.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = BuildText(textArea.transform, "Placeholder", UITextColorRole.Disabled);
        placeholder.text = PlaceholderFrom(copyRulesFrom);
        TextMeshProUGUI text = BuildText(textArea.transform, "Text", UITextColorRole.Primary);
        text.text = string.Empty;

        TMP_InputField input = root.AddComponent<TMP_InputField>();
        input.textViewport = (RectTransform)textArea.transform;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.targetGraphic = background;
        input.transition = Selectable.Transition.ColorTint;
        input.colors = ui.Theme.ButtonColors;
        input.fontAsset = text.font;
        input.pointSize = text.fontSize;
        input.onFocusSelectAll = true;
        StyleCaret(input);
        CopyRules(copyRulesFrom, input);
        return input;
    }

    private TextMeshProUGUI BuildText(Transform parent, string objectName, UITextColorRole colorRole)
    {
        GameObject textObject = ui.Empty(objectName, parent);
        ui.Stretch(textObject, 0f, 0f, 0f, 0f);
        TextMeshProUGUI text = ui.AddThemedText(textObject, UITextStyleRole.Body, colorRole);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private void StyleCaret(TMP_InputField input)
    {
        input.customCaretColor = true;
        input.caretColor = ui.Theme.GetTextColor(UITextColorRole.Primary);
        input.caretWidth = 1;
        Color selection = ui.Theme.GetTextColor(UITextColorRole.Accent);
        selection.a = SelectionAlpha;
        input.selectionColor = selection;
    }

    private void CopyRules(TMP_InputField source, TMP_InputField target)
    {
        if (source == null) return;
        target.characterLimit = source.characterLimit;
        target.lineType = source.lineType;
        target.characterValidation = source.characterValidation;
        // Content type last: it overrides validation and line type to match itself, unless it is Custom.
        target.contentType = source.contentType;
    }

    private string PlaceholderFrom(TMP_InputField source)
    {
        if (source != null && source.placeholder is TMP_Text oldPlaceholder && !string.IsNullOrWhiteSpace(oldPlaceholder.text))
        {
            return oldPlaceholder.text;
        }
        return DefaultPlaceholder;
    }
}
