using System.Collections.Generic;

/// <summary>
/// Where a quest belongs in the Journal and the HUD tracker. Plain C#, so it can be tested without
/// a network or a scene. Reads quest data and progress only; it changes nothing.
/// </summary>
public class QuestJournalRules
{
    /// <param name="progress">The player's progress on this quest, or null if they haven't accepted it.</param>
    /// <param name="allProgress">All of the player's quests, to check the quests this one needs first.</param>
    public JournalQuestGroup GetGroup(Quest quest, QuestProgress progress, int playerLevel, IList<QuestProgress> allProgress)
    {
        if (progress != null)
        {
            return progress.state switch
            {
                QuestState.InProgress => JournalQuestGroup.InProgress,
                QuestState.ReadyToTurnIn => JournalQuestGroup.ReadyToTurnIn,
                QuestState.Completed => JournalQuestGroup.Completed,
                _ => JournalQuestGroup.Locked,
            };
        }
        if (quest == null || playerLevel < quest.LevelRequirment) return JournalQuestGroup.Locked;
        return HasFinishedRequiredQuests(quest, allProgress) ? JournalQuestGroup.Available : JournalQuestGroup.Locked;
    }

    /// <summary>Only quests still being worked on go on the HUD tracker.</summary>
    public bool CanTrack(QuestProgress progress) =>
        progress != null && progress.quest != null &&
        (progress.state == QuestState.InProgress || progress.state == QuestState.ReadyToTurnIn);

    /// <returns>"Return to Chief Kahu", or a plain line when the quest has no giver set.</returns>
    public string GetTurnInLine(Quest quest)
    {
        string giver = GetGiverName(quest);
        return string.IsNullOrEmpty(giver) ? "Ready to turn in" : $"Return to {giver}";
    }

    public string GetGiverName(Quest quest) => quest != null && quest.Giver != null ? quest.Giver.NPCName : null;

    private bool HasFinishedRequiredQuests(Quest quest, IList<QuestProgress> allProgress)
    {
        if (quest.RequiredQuests == null) return true;
        foreach (Quest required in quest.RequiredQuests)
        {
            if (required != null && !IsCompleted(required, allProgress)) return false;
        }
        return true;
    }

    private bool IsCompleted(Quest quest, IList<QuestProgress> allProgress)
    {
        if (allProgress == null) return false;
        foreach (QuestProgress progress in allProgress)
        {
            if (progress != null && progress.quest == quest) return progress.state == QuestState.Completed;
        }
        return false;
    }
}
