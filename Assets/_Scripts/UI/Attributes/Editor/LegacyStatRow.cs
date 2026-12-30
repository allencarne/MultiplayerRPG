using UnityEngine;

/// <summary>Editor-only, for the one-time Attribute migration: what an old stat row showed.</summary>
public class LegacyStatRow
{
    public LegacyStatRow(StatType stat, string displayName, Sprite icon, Color color)
    {
        Stat = stat;
        DisplayName = displayName;
        Icon = icon;
        Color = color;
    }

    public StatType Stat { get; }
    public string DisplayName { get; }
    public Sprite Icon { get; }
    public Color Color { get; }
}
