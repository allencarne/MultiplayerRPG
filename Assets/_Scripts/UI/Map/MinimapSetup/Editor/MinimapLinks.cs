using UnityEngine;

/// <summary>What the minimaps get wired to while they're built into the Player prefab.</summary>
public class MinimapLinks
{
    public PlayerUI PlayerUI { get; set; }
    public Transform Player { get; set; }
    public MapIconSet Icons { get; set; }
    public Sprite Ring { get; set; }
}
