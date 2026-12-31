using UnityEngine;

/// <summary>What the world map panel gets wired to while it's built into the Player prefab.</summary>
public class WorldMapLinks
{
    public PlayerUI PlayerUI { get; set; }
    public Transform Player { get; set; }
    public PlayerQuest PlayerQuest { get; set; }
    public QuestList QuestList { get; set; }
    public MapIconSet Icons { get; set; }
    public Sprite Ring { get; set; }
    public Sprite QuestIcon { get; set; }
}
