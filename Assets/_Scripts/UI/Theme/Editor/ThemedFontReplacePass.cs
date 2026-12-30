using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Step 3: switches every text (and input field) using an old font to the new font.
/// Text whose material came from another font's atlas is fixed too, since that renders wrong glyphs.
/// Text that had an outline look gets the matching preset made for the new font.
/// </summary>
public class ThemedFontReplacePass : IThemedTextPass
{
    private const string KeptLookSection = "Kept its outline: switched to a new-font preset";
    private const string MismatchSection = "Fixed: material from another font's atlas (renders wrong glyphs)";
    private const string InputFieldSection = "Input fields switched to the new font";

    private readonly TMP_FontAsset newFont;
    private readonly TMP_FontAsset[] oldFonts;
    private readonly FontPresetFactory presetFactory;
    private Dictionary<Material, Material> presets = new Dictionary<Material, Material>();

    public ThemedFontReplacePass(TMP_FontAsset newFont, TMP_FontAsset[] oldFonts, FontPresetFactory presetFactory)
    {
        this.newFont = newFont;
        this.oldFonts = oldFonts;
        this.presetFactory = presetFactory;
    }

    public string Name => "Replace Old Fonts";
    public string PreviewVerb => "Would switch to the new font:";
    public string ApplyVerb => "Switched to the new font:";

    public void Begin(ThemedTextMigrationReport report, bool apply)
    {
        presets = presetFactory.Build(oldFonts, apply, report);
    }

    public int Process(GameObject root, string path, ThemedTextMigrationReport report, bool apply)
    {
        int count = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (ProcessText(text, path, report, apply)) count++;
        }
        foreach (TMP_InputField field in root.GetComponentsInChildren<TMP_InputField>(true))
        {
            if (ProcessInputField(field, path, report, apply)) count++;
        }
        return count;
    }

    private bool ProcessText(TMP_Text text, string path, ThemedTextMigrationReport report, bool apply)
    {
        bool isInstancePart = PrefabUtility.IsPartOfPrefabInstance(text);
        // Instances that don't override the font or material inherit the fix from the prefab that owns them.
        if (isInstancePart && !HasOverride(text, "m_fontAsset") && !HasOverride(text, "m_sharedMaterial")) return false;

        bool usesOldFont = IsOldFont(text.font);
        bool hasMismatchedMaterial = !usesOldFont && text.font == newFont && !MatchesNewAtlas(text.fontSharedMaterial);
        if (!usesOldFont && !hasMismatchedMaterial) return false;

        Material oldMaterial = text.fontSharedMaterial;
        bool keepsLook = oldMaterial != null && presets.ContainsKey(oldMaterial);
        if (keepsLook) report.AddLine(KeptLookSection, $"{path} > {text.name}");
        if (hasMismatchedMaterial) report.AddLine(MismatchSection, $"{path} > {text.name}");
        if (!apply) return true;

        Material preset = keepsLook ? presets[oldMaterial] : null;
        text.font = newFont;
        text.fontSharedMaterial = preset != null ? preset : newFont.material;
        // Script changes to a prefab instance must be recorded, or Unity can drop them on save.
        if (isInstancePart) PrefabUtility.RecordPrefabInstancePropertyModifications(text);
        return true;
    }

    // TMP_InputField keeps its own font setting, separate from its child texts.
    private bool ProcessInputField(TMP_InputField field, string path, ThemedTextMigrationReport report, bool apply)
    {
        if (!IsOldFont(field.fontAsset)) return false;
        if (PrefabUtility.IsPartOfPrefabInstance(field) && !HasOverride(field, "m_GlobalFontAsset")) return false;

        report.AddLine(InputFieldSection, $"{path} > {field.name}");
        if (!apply) return true;

        SerializedObject serialized = new SerializedObject(field);
        SerializedProperty font = serialized.FindProperty("m_GlobalFontAsset");
        if (font == null)
        {
            Debug.LogError($"Replace Old Fonts: '{field.name}' has no 'm_GlobalFontAsset' field; set its font by hand.", field);
            return false;
        }
        font.objectReferenceValue = newFont;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private bool MatchesNewAtlas(Material material)
    {
        return material != null && material.HasProperty("_MainTex") && material.GetTexture("_MainTex") == newFont.atlasTexture;
    }

    private bool HasOverride(Object target, string propertyPath)
    {
        SerializedProperty property = new SerializedObject(target).FindProperty(propertyPath);
        return property != null && property.prefabOverride;
    }

    private bool IsOldFont(TMP_FontAsset font)
    {
        return font != null && font != newFont && Array.IndexOf(oldFonts, font) >= 0;
    }
}
