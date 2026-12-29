using System.Collections.Generic;
using System.Text;

/// <summary>Collects what a Themed Text Migrator pass found or changed, for the Inspector report.</summary>
public class ThemedTextMigrationReport
{
    private readonly string previewVerb;
    private readonly string applyVerb;
    private readonly bool isApply;
    private readonly List<string> changedFiles = new List<string>();
    private readonly List<string> failedSaves = new List<string>();
    private readonly List<string> sectionOrder = new List<string>();
    private readonly Dictionary<string, SortedSet<string>> sections = new Dictionary<string, SortedSet<string>>();
    private readonly List<string> counterOrder = new List<string>();
    private readonly Dictionary<string, int> counters = new Dictionary<string, int>();
    private int changedCount;
    private bool wasCancelled;

    public ThemedTextMigrationReport(string previewVerb, string applyVerb, bool isApply)
    {
        this.previewVerb = previewVerb;
        this.applyVerb = applyVerb;
        this.isApply = isApply;
    }

    public void NoteChangedFile(string path, int count)
    {
        changedFiles.Add($"{path}: {count}");
        changedCount += count;
    }

    public void AddLine(string section, string line)
    {
        if (!sections.TryGetValue(section, out SortedSet<string> lines))
        {
            lines = new SortedSet<string>();
            sections.Add(section, lines);
            sectionOrder.Add(section);
        }
        lines.Add(line);
    }

    public void Increment(string counter)
    {
        if (!counters.ContainsKey(counter))
        {
            counters.Add(counter, 0);
            counterOrder.Add(counter);
        }
        counters[counter]++;
    }

    public void NoteFailedSave(string path) => failedSaves.Add(path);
    public void MarkCancelled() => wasCancelled = true;

    public string Summary()
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine($"{Verb} {changedCount} text objects in {changedFiles.Count} files.");
        foreach (string section in sectionOrder) text.AppendLine($"{section}: {sections[section].Count}");
        foreach (string counter in counterOrder) text.AppendLine($"{counter}: {counters[counter]}");
        if (failedSaves.Count > 0) text.AppendLine($"FAILED to save: {failedSaves.Count} (see Console)");
        if (wasCancelled) text.AppendLine("\nCancelled part-way. Run it again to finish; it skips what's already done.");
        text.Append("\nThe full list is in the Inspector.");
        return text.ToString();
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
        AppendSection(text, $"{Verb} {changedCount} text objects in {changedFiles.Count} files", changedFiles);
        foreach (string section in sectionOrder)
        {
            AppendSection(text, $"{section}: {sections[section].Count}", sections[section]);
        }
        foreach (string counter in counterOrder) text.AppendLine($"{counter}: {counters[counter]}");
        return text.ToString();
    }

    private string Verb => isApply ? applyVerb : previewVerb;

    private void AppendSection(StringBuilder text, string heading, IEnumerable<string> lines)
    {
        text.AppendLine(heading);
        foreach (string line in lines) text.AppendLine("  - " + line);
        text.AppendLine();
    }
}
