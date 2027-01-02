using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The map's icons and wording for every kind of marker, shared by the world map and the minimaps.
/// Swap in your own sprites here; the generated ones are only a starting point.
/// </summary>
[CreateAssetMenu(fileName = "SO_MapIcons", menuName = "Scriptable Objects/Map/Map Icon Set")]
public class MapIconSet : ScriptableObject
{
    [SerializeField] private List<MapIconEntry> entries = new List<MapIconEntry>();
    [SerializeField] private Sprite playerIcon;
    [Tooltip("Other players on the map. Empty uses the player icon.")]
    [SerializeField] private Sprite allyIcon;
    [Tooltip("The Quests line on the completion card.")]
    [SerializeField] private Sprite questIcon;
    [Tooltip("Zoom over which markers fade in and out at the edges of their range.")]
    [SerializeField, Min(0f)] private float zoomFade = 0.6f;
    [Tooltip("Player, ally and icon tint colours come from the current theme's Map palette.")]
    [SerializeField] private UIThemeSettings themeSettings;

    // Used only when themeSettings is not assigned, so the map still draws.
    [NonSerialized] private UIMapPalette fallbackColors;

    public IReadOnlyList<MapIconEntry> Entries => entries;
    public Sprite PlayerIcon => playerIcon;
    public Color PlayerColor => MapColors.Player;
    public Sprite AllyIcon => allyIcon != null ? allyIcon : playerIcon;
    public Color AllyColor => MapColors.Ally;
    public Sprite QuestIcon => questIcon;
    public float ZoomFade => zoomFade;

    private UIMapPalette MapColors
    {
        get
        {
            if (themeSettings != null && themeSettings.CurrentTheme != null) return themeSettings.CurrentTheme.Map;
            return fallbackColors ??= new UIMapPalette();
        }
    }

    /// <summary>The tint for an entry's icon, before or after the player has finished it.</summary>
    public Color GetIconColor(MapIconEntry entry, bool isDone) =>
        MapColors.GetIconTint(isDone ? entry.CompletedTint : entry.IconTint);

    public bool TryGet(MapMarkerKind kind, out MapIconEntry entry)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Kind != kind) continue;
            entry = entries[i];
            return true;
        }
        entry = null;
        return false;
    }

    /// <summary>For the editor tool that makes the starting icon set.</summary>
    public void SetUp(List<MapIconEntry> newEntries, Sprite newPlayerIcon)
    {
        entries = newEntries;
        playerIcon = newPlayerIcon;
    }
}
