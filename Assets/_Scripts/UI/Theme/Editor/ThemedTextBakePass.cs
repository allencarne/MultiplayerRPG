using System;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step 2: writes the Default theme's font (and material, if the theme sets one) into each
/// ThemedText's saved TMP font, so the Editor shows what the game shows and old fonts lose
/// their references. Run it again whenever you change the Default theme's fonts.
/// </summary>
public class ThemedTextBakePass : IThemedTextPass
{
    private const string PresetSection =
        "Still on the old font: uses a material preset (make a preset for the new font and set it as the theme's Material, or switch Apply Font on)";
    private const string UnthemedSection = "Still on an old font: no ThemedText (run Step 1, or change it by hand)";

    private readonly UITheme theme;
    private readonly TMP_FontAsset[] oldFonts;

    public ThemedTextBakePass(UITheme theme, TMP_FontAsset[] oldFonts)
    {
        this.theme = theme;
        this.oldFonts = oldFonts;
    }

    public string Name => "Bake Theme Fonts";
    public string PreviewVerb => "Would bake the theme font into";
    public string ApplyVerb => "Baked the theme font into";

    public void Begin(ThemedTextMigrationReport report, bool apply) { }

    public int Process(GameObject root, string path, ThemedTextMigrationReport report, bool apply)
    {
        int count = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            ThemedText themed = text.GetComponent<ThemedText>();
            bool isInstancePart = PrefabUtility.IsPartOfPrefabInstance(text);

            // An instance that doesn't override the font inherits it from the prefab that owns it,
            // which gets baked when that prefab is processed.
            if (isInstancePart && !IsFontOverridden(text)) continue;

            if (themed == null)
            {
                if (!isInstancePart && IsOldFont(text.font)) report.AddLine(UnthemedSection, $"{path} > {text.name}");
                continue;
            }
            if (!TryGetStyle(themed, out UITheme.TextStyle style, out bool appliesFont)) continue;
            if (style.Font == null || text.font == style.Font) continue;

            if (!appliesFont)
            {
                report.AddLine(PresetSection, $"{path} > {text.name} ({text.fontSharedMaterial.name})");
                continue;
            }

            if (apply) Bake(text, style, isInstancePart);
            count++;
        }
        return count;
    }

    private void Bake(TMP_Text text, UITheme.TextStyle style, bool isInstancePart)
    {
        text.font = style.Font;
        text.fontSharedMaterial = style.Material != null ? style.Material : style.Font.material;
        // Script changes to a prefab instance must be recorded, or Unity can drop them on save.
        if (isInstancePart) PrefabUtility.RecordPrefabInstancePropertyModifications(text);
    }

    private bool TryGetStyle(ThemedText themed, out UITheme.TextStyle style, out bool appliesFont)
    {
        SerializedObject serialized = new SerializedObject(themed);
        SerializedProperty styleRole = serialized.FindProperty("styleRole");
        SerializedProperty applyFont = serialized.FindProperty("applyFont");
        if (styleRole == null || applyFont == null)
        {
            Debug.LogError($"Bake Theme Fonts: ThemedText on '{themed.name}' is missing 'styleRole' or 'applyFont'. Were they renamed?", themed);
            style = default;
            appliesFont = false;
            return false;
        }

        style = theme.GetTextStyle((UITextStyleRole)styleRole.enumValueIndex);
        appliesFont = applyFont.boolValue;
        return true;
    }

    private bool IsFontOverridden(TMP_Text text)
    {
        SerializedProperty font = new SerializedObject(text).FindProperty("m_fontAsset");
        return font != null && font.prefabOverride;
    }

    private bool IsOldFont(TMP_FontAsset font)
    {
        return font != null && oldFonts != null && Array.IndexOf(oldFonts, font) >= 0;
    }
}
