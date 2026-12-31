/// <summary>What a map marker stands for. The map picks the icon, tooltip and zoom range from this.</summary>
/// <remarks>Saved by number in MapDefinition assets and scenes: add new kinds at the end only.</remarks>
public enum MapMarkerKind
{
    Area,
    Landmark,
    Waypoint,
    Statue,
    Chest,
    QuestGiver,
    Vendor,
    /// <summary>An event running now, from a totem anyone can join.</summary>
    Event,
    /// <summary>An NPC who upgrades gear (the Refiner).</summary>
    Upgrades,
    /// <summary>A totem waiting for someone to start its event.</summary>
    Totem,
}
