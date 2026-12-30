/// <summary>One-time. The player prefab's parts the Journal and HUD tracker get wired to.</summary>
public struct JournalSources
{
    public Player Player;
    public PlayerUI PlayerUI;
    public PlayerQuest PlayerQuest;
    public PlayerStats PlayerStats;
    public QuestTracking Tracking;
    public NearbyEvents NearbyEvents;
    public QuestList QuestList;
    public RichTextTheme RichText;
    public QuestInfoPanel QuestInfo;
}
