using System;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step 1: adds ThemedText to text that doesn't have it yet.
/// Text inside a nested prefab or a variant's base is skipped here; it is handled in the
/// prefab that owns it, so instances inherit the component instead of getting overrides.
/// </summary>
public class ThemedTextAddPass : IThemedTextPass
{
    private const string PresetSection = "Font left alone because it uses a material preset";
    private const string UncoveredSection = "Not covered: text inside prefabs outside the scanned folders";
    private const string OtherFontCounter = "Skipped because it uses a different font";

    private readonly ThemedTextAdder adder;
    private readonly Func<string, bool> isScannedPrefab;

    public ThemedTextAddPass(ThemedTextAdder adder, Func<string, bool> isScannedPrefab)
    {
        this.adder = adder;
        this.isScannedPrefab = isScannedPrefab;
    }

    public string Name => "Add ThemedText";
    public string PreviewVerb => "Would add ThemedText to";
    public string ApplyVerb => "Added ThemedText to";

    public void Begin(ThemedTextMigrationReport report, bool apply) { }

    public int Process(GameObject root, string path, ThemedTextMigrationReport report, bool apply)
    {
        int count = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (adder.HasThemedText(text)) continue;
            bool usesTargetFont = adder.UsesTargetFont(text);
            if (PrefabUtility.IsPartOfPrefabInstance(text))
            {
                if (usesTargetFont) NoteIfSourceNotScanned(text, report);
                continue;
            }
            if (!usesTargetFont)
            {
                report.Increment(OtherFontCounter);
                continue;
            }

            bool applyFont = !adder.UsesMaterialPreset(text);
            if (!applyFont) report.AddLine(PresetSection, $"{path} > {text.name} ({text.fontSharedMaterial.name})");
            if (apply) adder.Add(text, applyFont);
            count++;
        }
        return count;
    }

    private void NoteIfSourceNotScanned(TMP_Text text, ThemedTextMigrationReport report)
    {
        string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(text);
        if (!isScannedPrefab(sourcePath)) report.AddLine(UncoveredSection, sourcePath);
    }
}
