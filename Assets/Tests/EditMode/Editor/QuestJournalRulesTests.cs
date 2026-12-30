using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class QuestJournalRulesTests
{
    private readonly QuestJournalRules rules = new QuestJournalRules();
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object item in created) Object.DestroyImmediate(item);
        created.Clear();
    }

    [Test]
    public void GetGroup_AcceptedQuest_FollowsItsState()
    {
        Quest quest = MakeQuest("a", 1);
        QuestProgress progress = new QuestProgress(quest);

        Assert.AreEqual(JournalQuestGroup.InProgress, rules.GetGroup(quest, progress, 1, null));
        progress.state = QuestState.ReadyToTurnIn;
        Assert.AreEqual(JournalQuestGroup.ReadyToTurnIn, rules.GetGroup(quest, progress, 1, null));
        progress.state = QuestState.Completed;
        Assert.AreEqual(JournalQuestGroup.Completed, rules.GetGroup(quest, progress, 1, null));
    }

    [Test]
    public void GetGroup_NotAccepted_IsLockedBelowItsLevel()
    {
        Quest quest = MakeQuest("a", 5);

        Assert.AreEqual(JournalQuestGroup.Locked, rules.GetGroup(quest, null, 4, null));
        Assert.AreEqual(JournalQuestGroup.Available, rules.GetGroup(quest, null, 5, null));
    }

    [Test]
    public void GetGroup_NotAccepted_IsLockedUntilRequiredQuestIsCompleted()
    {
        Quest first = MakeQuest("first", 1);
        Quest second = MakeQuest("second", 1);
        second.RequiredQuests = new List<Quest> { first };
        QuestProgress firstProgress = new QuestProgress(first);
        List<QuestProgress> all = new List<QuestProgress> { firstProgress };

        Assert.AreEqual(JournalQuestGroup.Locked, rules.GetGroup(second, null, 1, all));
        firstProgress.state = QuestState.Completed;
        Assert.AreEqual(JournalQuestGroup.Available, rules.GetGroup(second, null, 1, all));
    }

    [Test]
    public void CanTrack_OnlyQuestsStillBeingWorkedOn()
    {
        QuestProgress progress = new QuestProgress(MakeQuest("a", 1));

        Assert.IsTrue(rules.CanTrack(progress));
        progress.state = QuestState.ReadyToTurnIn;
        Assert.IsTrue(rules.CanTrack(progress));
        progress.state = QuestState.Completed;
        Assert.IsFalse(rules.CanTrack(progress));
        Assert.IsFalse(rules.CanTrack(null));
    }

    [Test]
    public void GetTurnInLine_NamesTheGiver_OrFallsBack()
    {
        Quest quest = MakeQuest("a", 1);
        Assert.AreEqual("Ready to turn in", rules.GetTurnInLine(quest));

        NPCData giver = ScriptableObject.CreateInstance<NPCData>();
        created.Add(giver);
        giver.NPCName = "Chief Kahu";
        quest.Giver = giver;
        Assert.AreEqual("Return to Chief Kahu", rules.GetTurnInLine(quest));
    }

    private Quest MakeQuest(string id, int level)
    {
        Quest quest = ScriptableObject.CreateInstance<Quest>();
        created.Add(quest);
        quest.QuestID = id;
        quest.QuestName = id;
        quest.LevelRequirment = level;
        quest.Objectives = new List<QuestObjective> { new QuestObjective { ObjectiveID = "x", Description = "Do it", RequiredAmount = 1 } };
        return quest;
    }
}
