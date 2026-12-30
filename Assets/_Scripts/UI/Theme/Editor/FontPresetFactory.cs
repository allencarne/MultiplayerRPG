using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes material presets for the new font that copy the look (outline, underlay, glow) of an old
/// font's default material, e.g. "Dream Orphans SDF - Black Outline". Combat text keeps its outline
/// after the font swap instead of turning plain.
/// </summary>
public class FontPresetFactory
{
    private const string PresetsSection = "Outline presets for the new font";
    private const float EffectThreshold = 0.001f;

    private readonly TMP_FontAsset newFont;

    public FontPresetFactory(TMP_FontAsset newFont)
    {
        this.newFont = newFont;
    }

    /// <summary>Maps each old font's default material to the new font's matching preset.</summary>
    /// <param name="create">False for a preview: missing presets are listed but not created (mapped to null).</param>
    public Dictionary<Material, Material> Build(TMP_FontAsset[] oldFonts, bool create, ThemedTextMigrationReport report)
    {
        Dictionary<Material, Material> presets = new Dictionary<Material, Material>();
        foreach (TMP_FontAsset oldFont in oldFonts)
        {
            if (oldFont == null || oldFont.material == null || !HasVisibleEffect(oldFont.material)) continue;

            string path = PresetPathFor(oldFont);
            Material preset = AssetDatabase.LoadAssetAtPath<Material>(path);
            string action = preset != null ? "Using existing " : create ? "Created " : "Would create ";
            if (preset == null && create) preset = CreatePreset(oldFont.material, path);
            report.AddLine(PresetsSection, action + path);
            presets[oldFont.material] = preset;
        }
        return presets;
    }

    private bool HasVisibleEffect(Material material)
    {
        return GetFloat(material, "_OutlineWidth") > EffectThreshold
               || Mathf.Abs(GetFloat(material, "_FaceDilate")) > EffectThreshold
               || material.IsKeywordEnabled("UNDERLAY_ON")
               || material.IsKeywordEnabled("UNDERLAY_INNER")
               || material.IsKeywordEnabled("GLOW_ON");
    }

    private Material CreatePreset(Material oldMaterial, string path)
    {
        // Copy the old look (shader, colors, outline, keywords), then point it at the new font's atlas
        // and take the atlas-specific values from the new font's own material.
        Material preset = new Material(oldMaterial);
        Material baseMaterial = newFont.material;
        preset.SetTexture("_MainTex", newFont.atlasTexture);
        CopyFloat(baseMaterial, preset, "_TextureWidth");
        CopyFloat(baseMaterial, preset, "_TextureHeight");
        CopyFloat(baseMaterial, preset, "_GradientScale");
        CopyFloat(baseMaterial, preset, "_WeightNormal");
        CopyFloat(baseMaterial, preset, "_WeightBold");
        ShaderUtilities.UpdateShaderRatios(preset);
        AssetDatabase.CreateAsset(preset, path);
        return preset;
    }

    // "Font_built titling bd - Black Outline" -> "<new font folder>/Dream Orphans SDF - Black Outline.mat"
    private string PresetPathFor(TMP_FontAsset oldFont)
    {
        string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(newFont)).Replace('\\', '/');
        int separator = oldFont.name.LastIndexOf(" - ", System.StringComparison.Ordinal);
        string look = separator >= 0 ? oldFont.name.Substring(separator + 3) : oldFont.name;
        return $"{folder}/{newFont.name} - {look}.mat";
    }

    private float GetFloat(Material material, string property)
    {
        return material.HasProperty(property) ? material.GetFloat(property) : 0f;
    }

    private void CopyFloat(Material from, Material to, string property)
    {
        if (from.HasProperty(property) && to.HasProperty(property)) to.SetFloat(property, from.GetFloat(property));
    }
}
