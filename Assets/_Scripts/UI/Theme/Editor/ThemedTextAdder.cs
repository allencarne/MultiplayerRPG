using System;
using TMPro;
using UnityEditor;

/// <summary>
/// Decides which existing text objects should get a ThemedText, and adds it with settings that
/// keep today's look: font follows the theme, size and color stay as they are.
/// </summary>
public class ThemedTextAdder
{
    // Used only to pre-pick a style role; sizes aren't applied until you turn Apply Size on.
    private const float SmallBelow = 6f;
    private const float BodyBelow = 10f;
    private const float HeaderBelow = 14f;

    private readonly UIThemeSettings settings;
    private readonly SerializedFieldWriter writer;
    private readonly TMP_FontAsset[] onlyFonts;
    private readonly bool guessStyleFromFontSize;

    public ThemedTextAdder(UIThemeSettings settings, SerializedFieldWriter writer, TMP_FontAsset[] onlyFonts,
        bool guessStyleFromFontSize)
    {
        this.settings = settings;
        this.writer = writer;
        this.onlyFonts = onlyFonts;
        this.guessStyleFromFontSize = guessStyleFromFontSize;
    }

    public bool HasThemedText(TMP_Text text) => text.GetComponent<ThemedText>() != null;

    public bool UsesTargetFont(TMP_Text text)
    {
        if (onlyFonts == null || onlyFonts.Length == 0) return true;
        return Array.IndexOf(onlyFonts, text.font) >= 0;
    }

    // Swapping the font resets the material, which would strip an outline or shadow preset.
    public bool UsesMaterialPreset(TMP_Text text)
    {
        return text.font != null && text.fontSharedMaterial != null && text.fontSharedMaterial != text.font.material;
    }

    public void Add(TMP_Text text, bool applyFont)
    {
        ThemedText themed = text.gameObject.AddComponent<ThemedText>();
        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "styleRole", (int)ChooseStyle(text.fontSize));
        writer.SetBool(serialized, "applyFont", applyFont);
        writer.SetBool(serialized, "applySize", false);
        writer.SetBool(serialized, "applyColor", false);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private UITextStyleRole ChooseStyle(float fontSize)
    {
        if (!guessStyleFromFontSize) return UITextStyleRole.Body;
        if (fontSize < SmallBelow) return UITextStyleRole.Small;
        if (fontSize < BodyBelow) return UITextStyleRole.Body;
        if (fontSize < HeaderBelow) return UITextStyleRole.Header;
        return UITextStyleRole.Title;
    }
}
