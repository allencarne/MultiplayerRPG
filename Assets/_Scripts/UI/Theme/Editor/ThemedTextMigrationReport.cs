using System.Collections.Generic;
using System.Text;

/// <summary>Collects what the Themed Text Migrator found or changed, for the Inspector report.</summary>
public class ThemedTextMigrationReport
{
    private readonly bool isApply;
    private readonly List<string> changedFiles = new List<string>();
    private readonly List<string> materialPresetTexts = new List<string>();
    private readonly SortedSet<string> uncoveredPrefabs = new SortedSet<string>();
    private readonly List<string> failedSaves = new List<string>();
    private int addedCount;
    private int otherFontCount;
    private bool wasCancelled;

    public ThemedTextMigrationReport(bool isApply)
    {
        this.isApply = isApply;
    }

    public void NoteChangedFile(string path, int count)
    {
        changedFiles.Add($"{path}: {count}");
        addedCount += count;
    }

    public void NoteMaterialPreset(string path, string objectName, string materialName)
    {
        materialPresetTexts.Add($"{path} > {objectName} ({materialName})");
    }

    public void NoteUncoveredPrefab(string path) => uncoveredPrefabs.Add(path);
    public void NoteFailedSave(string path) => failedSaves.Add(path);
    public void CountOtherFont() => otherFontCount++;
    public void MarkCancelled() => wasCancelled = true;

    public string Summary()
    {
        string verb = isApply ? "Added ThemedText to" : "Would add ThemedText to";
        string cancelled = wasCancelled ? "\n\nCancelled part-way. Run it again to finish; it skips text already done." : "";
        return $"{verb} {addedCount} text objects in {changedFiles.Count} files.\n" +
               $"Font left alone (material preset): {materialPresetTexts.Count}\n" +
               $"Skipped (different font): {otherFontCount}\n" +
               $"Prefabs outside the scanned folders: {uncoveredPrefabs.Count}" +
               (failedSaves.Count > 0 ? $"\nFAILED to save: {failedSaves.Count} (see Console)" : "") + cancelled +
               "\n\nThe full list is in the Inspector.";
    }

    public string ToText()
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine(isApply ? "APPLIED" : "PREVIEW: nothing was changed");
        if (wasCancelled) text.AppendLine("Cancelled part-way; run again to finish.");
        text.AppendLine();

        if (failedSaves.Count > 0)
        {
            AppendSection(text, $"FAILED to save (often missing scripts; see Console): {failedSaves.Count}", failedSaves);
        }

        AppendSection(text, $"Text getting ThemedText: {addedCount} in {changedFiles.Count} files", changedFiles);
        AppendSection(text, $"Font left alone because it uses a material preset: {materialPresetTexts.Count}",
            materialPresetTexts);
        text.AppendLine($"Skipped because it uses a different font: {otherFontCount}");
        text.AppendLine();
        AppendSection(text, $"Not covered: text inside prefabs outside the scanned folders: {uncoveredPrefabs.Count}",
            uncoveredPrefabs);
        return text.ToString();
    }

    private void AppendSection(StringBuilder text, string heading, IEnumerable<string> lines)
    {
        text.AppendLine(heading);
        foreach (string line in lines) text.AppendLine("  - " + line);
        text.AppendLine();
    }
}
