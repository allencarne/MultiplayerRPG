using System;
using UnityEngine;

/// <summary>
/// Something that changes a map marker's look for this player, such as an NPC's quest icon: a
/// different sprite, a line of tooltip text, or hiding the marker while there's nothing to show.
/// </summary>
public interface IMapMarkerLook
{
    /// <summary>True while the marker shouldn't show at all.</summary>
    bool IsHidden { get; }

    /// <summary>The sprite to show instead of the kind's icon. Null keeps the kind's icon.</summary>
    Sprite Icon { get; }

    /// <summary>A line for the tooltip, such as "Ready to turn in". Empty for none.</summary>
    string Note { get; }

    event Action LookChanged;
}
