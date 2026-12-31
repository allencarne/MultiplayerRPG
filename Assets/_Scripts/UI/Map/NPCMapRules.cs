/// <summary>
/// Which NPCs the map marks, and as what. Only NPCs players travel to are marked (shops, upgrades and
/// quest givers), so guards, patrols and villagers don't clutter it.
/// </summary>
public class NPCMapRules
{
    /// <returns>False for NPCs the map leaves off.</returns>
    public bool TryGetKind(NPCData data, out MapMarkerKind kind)
    {
        kind = MapMarkerKind.Vendor;
        if (data == null) return false;
        // Quest givers by role; a vendor with a quest still reads as a shop, which is what they mostly are.
        if (data.Quests != null && data.Quests.Count > 0 && data.npcClass == NPCClass.Quest)
        {
            kind = MapMarkerKind.QuestGiver;
            return true;
        }
        if (data.VendorItems != null && data.VendorItems.Length > 0)
        {
            kind = MapMarkerKind.Vendor;
            return true;
        }
        if (data.npcClass == NPCClass.Refiner)
        {
            kind = MapMarkerKind.Upgrades;
            return true;
        }
        return false;
    }
}
