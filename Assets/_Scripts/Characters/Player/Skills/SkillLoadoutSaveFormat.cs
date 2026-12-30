using System;
using System.Globalization;
using System.Text;

/// <summary>
/// Turns a list of picks into the text kept in the save ("0,-1,2") and back. Bad or missing
/// entries read as None, so a damaged save loses a pick instead of breaking the load.
/// </summary>
public class SkillLoadoutSaveFormat
{
    /// <summary>Raise when the saved skill tree format changes, and add a migration in PlayerSave.</summary>
    public const int CurrentVersion = 1;

    private const char Separator = ',';

    public string Format(int[] choices)
    {
        if (choices == null || choices.Length == 0) return string.Empty;
        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < choices.Length; i++)
        {
            if (i > 0) builder.Append(Separator);
            builder.Append(choices[i].ToString(CultureInfo.InvariantCulture));
        }
        return builder.ToString();
    }

    public int[] Parse(string text)
    {
        if (string.IsNullOrEmpty(text)) return Array.Empty<int>();
        string[] parts = text.Split(Separator);
        int[] choices = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            bool isNumber = int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value);
            choices[i] = isNumber && value >= 0 ? value : SkillLoadout.None;
        }
        return choices;
    }
}
