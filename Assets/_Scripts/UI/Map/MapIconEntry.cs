using System;
using UnityEngine;

/// <summary>How one kind of map marker looks and reads: its icon, its tooltip words, and the zoom it shows at.</summary>
[Serializable]
public class MapIconEntry
{
    [SerializeField] private MapMarkerKind kind;
    [Tooltip("Empty shows the marker's name instead of an icon, like an area name.")]
    [SerializeField] private Sprite icon;
    [Tooltip("Used once the player has finished it (a statue prayed at, a chest opened). Empty keeps the icon.")]
    [SerializeField] private Sprite completedIcon;
    [Tooltip("The tooltip's second line, such as Praying Statue.")]
    [SerializeField] private string kindLabel;
    [SerializeField] private string doneText;
    [SerializeField] private string notDoneText;
    [Tooltip("Shows the marker's name under its icon.")]
    [SerializeField] private bool showsName;
    [Tooltip("Zoom (UI pixels per world unit) where it's fully shown. Max 0 = no limit. The map fits at about 1.4.")]
    [SerializeField] private Vector2 shownZoom;
    [Tooltip("Counted on the completion card under this name, such as Statues. Empty = not counted.")]
    [SerializeField] private string completionLabel;

    public MapIconEntry(MapMarkerKind kind, Sprite icon, Sprite completedIcon, string kindLabel, string doneText,
        string notDoneText, bool showsName, Vector2 shownZoom, string completionLabel)
    {
        this.kind = kind;
        this.icon = icon;
        this.completedIcon = completedIcon;
        this.kindLabel = kindLabel;
        this.doneText = doneText;
        this.notDoneText = notDoneText;
        this.showsName = showsName;
        this.shownZoom = shownZoom;
        this.completionLabel = completionLabel;
    }

    public MapMarkerKind Kind => kind;
    public Sprite Icon => icon;
    public Sprite CompletedIcon => completedIcon != null ? completedIcon : icon;
    public string KindLabel => kindLabel;
    public string DoneText => doneText;
    public string NotDoneText => notDoneText;
    public bool IsNameOnly => icon == null;
    public bool ShowsName => showsName || icon == null;
    public Vector2 ShownZoom => shownZoom;
    public string CompletionLabel => completionLabel;
    public bool CountsToCompletion => !string.IsNullOrEmpty(completionLabel);
}
