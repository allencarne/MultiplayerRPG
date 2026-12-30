using System.Collections.Generic;

/// <summary>
/// The Quest Info panel's decisions, kept apart from the UI so they can be tested: which mode a
/// quest is in at an NPC, how many bag slots an action needs, and the progress to show.
/// </summary>
public class QuestPanelRules
{
    /// <param name="progress">The player's progress on the quest, or null if not accepted.</param>
    /// <param name="npcId">The NPC the panel was opened at.</param>
    /// <param name="npcQuests">The quests that NPC gives. May be null.</param>
    public QuestPanelMode GetMode(Quest quest, QuestProgress progress, string npcId, IList<Quest> npcQuests)
    {
        if (progress == null) return QuestPanelMode.Offer;
        if (progress.state == QuestState.ReadyToTurnIn && IsTurnInNpc(quest, npcId, npcQuests)) return QuestPanelMode.TurnIn;

        // Talking to a talk objective's NPC completes it, so the quest can be handed in right then.
        if (progress.state == QuestState.InProgress && HasOpenTalkObjective(progress, npcId)) return QuestPanelMode.TurnIn;
        return QuestPanelMode.InProgress;
    }

    /// <returns>The free bag slots the panel's main action needs: starter items to accept, rewards to turn in.</returns>
    public int GetSlotsNeeded(Quest quest, QuestPanelMode mode)
    {
        if (quest == null) return 0;
        return mode switch
        {
            QuestPanelMode.Offer => CountItems(quest.QuestStarter),
            QuestPanelMode.TurnIn => CountItems(quest.QuestRewards),
            _ => 0,
        };
    }

    /// <returns>How far along an objective is: the player's count once accepted, zero before.</returns>
    public int GetCurrentAmount(QuestProgress progress, int objectiveIndex)
    {
        if (progress == null || progress.objectives == null) return 0;
        if (objectiveIndex < 0 || objectiveIndex >= progress.objectives.Count) return 0;
        return progress.objectives[objectiveIndex].CurrentAmount;
    }

    private bool IsTurnInNpc(Quest quest, string npcId, IList<Quest> npcQuests)
    {
        if (quest.HasTalkObjective()) return quest.GetReceiverID() == npcId;
        return npcQuests != null && npcQuests.Contains(quest);
    }

    private bool HasOpenTalkObjective(QuestProgress progress, string npcId)
    {
        foreach (QuestObjective objective in progress.objectives)
        {
            if (objective.type == ObjectiveType.Talk && objective.ObjectiveID == npcId && !objective.IsCompleted) return true;
        }
        return false;
    }

    private int CountItems(Item[] items)
    {
        if (items == null) return 0;
        int count = 0;
        foreach (Item item in items)
        {
            if (item != null) count++;
        }
        return count;
    }
}
