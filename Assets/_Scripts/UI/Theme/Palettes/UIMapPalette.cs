using System;
using UnityEngine;

/// <summary>Map colours for one theme: the player's and allies' arrows, and the tints map icons can ask for.</summary>
/// <remarks>Defaults are the values SO_MapIcons held before colours moved to the UI theme.</remarks>
[Serializable]
public class UIMapPalette
{
    [SerializeField] private Color player = new Color(0f, 0.349f, 1f);
    [SerializeField] private Color ally = new Color(0.25f, 0.85f, 0.35f);

    [Header("Icon tints")]
    [Tooltip("For icons of things not done yet, such as a statue not prayed at.")]
    [SerializeField] private Color darkIcon = Color.black;
    [Tooltip("For icons that are waiting, such as a totem nobody has started.")]
    [SerializeField] private Color fadedIcon = new Color(0.7f, 0.7f, 0.7f, 0.85f);

    public Color Player => player;
    public Color Ally => ally;

    public Color GetIconTint(UIMapIconTint tint) => tint switch
    {
        UIMapIconTint.Dark => darkIcon,
        UIMapIconTint.Faded => fadedIcon,
        _ => Color.white
    };
}
