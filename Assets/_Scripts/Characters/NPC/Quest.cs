using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Quest/New Quest")]
public class Quest : ScriptableObject
{
    public string QuestID;
    public string QuestName;
    public int LevelRequirment;
    [TextArea(3, 8)] public string Instructions;
    [TextArea(3, 8)] public string Deliver;
    [Tooltip("The NPC who gives this quest and takes it back. The Journal and HUD tracker name them " +
             "(\"Return to Chief Kahu\"). Optional: leave empty and they just say the quest is ready to turn in.")]
    public NPCData Giver;

    [Header("Requirements")]
    public List<Quest> RequiredQuests;

    [Header("Objectives")]
    public List<QuestObjective> Objectives;

    [Header("Rewards")]
    public int expReward;
    public int goldReward;

    public Item[] QuestStarter;
    public Item[] QuestRewards;

    public string GetReceiverID()
    {
        QuestObjective talkObjective = Objectives.Find(o => o.type == ObjectiveType.Talk);
        return talkObjective != null ? talkObjective.ObjectiveID : null;
    }

    public bool HasTalkObjective()
    {
        return Objectives.Exists(o => o.type == ObjectiveType.Talk);
    }
}

public enum QuestState 
{
    Unavailable,
    Available,
    InProgress,
    ReadyToTurnIn,
    Completed,
    None
}