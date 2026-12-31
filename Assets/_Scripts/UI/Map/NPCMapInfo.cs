/// <summary>
/// What the map knows about an NPC it marks: the NPC's prefab parts, read for its quest state, and
/// whether its marker only shows while it has a quest for the player (guards, villagers and so on).
/// </summary>
public class NPCMapInfo
{
    public NPCMapInfo(NPC npc, NPCQuest quest, NPCQuestIcon questIcons, bool isHiddenWhenIdle)
    {
        Npc = npc;
        Quest = quest;
        QuestIcons = questIcons;
        IsHiddenWhenIdle = isHiddenWhenIdle;
    }

    public NPC Npc { get; }
    public NPCQuest Quest { get; }
    public NPCQuestIcon QuestIcons { get; }
    public bool IsHiddenWhenIdle { get; }
}
