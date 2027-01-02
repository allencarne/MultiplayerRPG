using System;
using UnityEngine;

/// <summary>Chat colours for one theme: each channel's colour, and the timestamp before each line.</summary>
/// <remarks>Defaults are the colours the ChatCategory assets held before colours moved to the UI theme.</remarks>
[Serializable]
public class UIChatPalette
{
    [Header("Player channels")]
    [SerializeField] private Color say = Color.white;
    [SerializeField] private Color world = new Color(0.949f, 0.698f, 0.478f);
    [SerializeField] private Color whisper = new Color(0.906f, 0.608f, 0.949f);
    [SerializeField] private Color party = new Color(0.486f, 0.753f, 1f);
    [SerializeField] private Color guild = new Color(0.447f, 0.859f, 0.494f);
    [SerializeField] private Color trade = new Color(0.851f, 0.690f, 0.549f);

    [Header("Game messages")]
    [SerializeField] private Color system = new Color(1f, 0.761f, 0.278f);
    [SerializeField] private Color error = new Color(0.941f, 0.392f, 0.392f);
    [SerializeField] private Color loot = new Color(0.624f, 0.827f, 1f);
    [SerializeField] private Color combat = new Color(0.941f, 0.604f, 0.451f);
    [SerializeField] private Color gameEvent = new Color(0.498f, 0.890f, 0.831f);
    [SerializeField] private Color social = new Color(0.784f, 0.722f, 0.604f);

    [Header("Lines")]
    [SerializeField] private Color timestamp = new Color(0.6f, 0.6f, 0.6f);

    public Color Timestamp => timestamp;

    public Color GetChannelColor(ChatCategory category) => category switch
    {
        ChatCategory.World => world,
        ChatCategory.Whisper => whisper,
        ChatCategory.Party => party,
        ChatCategory.Guild => guild,
        ChatCategory.Trade => trade,
        ChatCategory.System => system,
        ChatCategory.Error => error,
        ChatCategory.Loot => loot,
        ChatCategory.Combat => combat,
        ChatCategory.Event => gameEvent,
        ChatCategory.Social => social,
        _ => say
    };
}
