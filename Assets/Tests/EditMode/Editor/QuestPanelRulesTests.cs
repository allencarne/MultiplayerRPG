using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class QuestPanelRulesTests
{
    const string GiverId = "giver";
    const string ReceiverId = "receiver";

    QuestPanelRules rules;
    readonly List<Object> created = new List<Object>();

    [SetUp]
    public void SetUp() => rules = new QuestPanelRules();

    [TearDown]
    public void TearDown()
    {
        foreach (Object asset in created) Object.DestroyImmediate(asset);
        created.Clear();
    }

    [Test]
    public void NotAccepted_IsOffer()
    {
        Quest quest = MakeQuest(Objective(ObjectiveType.Kill, "seagull", 5));

        Assert.AreEqual(QuestPanelMode.Offer, rules.GetMode(quest, null, GiverId, new List<Quest> { quest }));
    }

    [Test]
    public void ReadyQuest_TurnsInOnlyAtItsGiver()
    {
        Quest quest = MakeQuest(Objective(ObjectiveType.Kill, "seagull", 1));
        QuestProgress progress = new QuestProgress(quest);
        progress.objectives[0].CurrentAmount = 1;
        progress.CheckCompletion();

        Assert.AreEqual(QuestPanelMode.TurnIn, rules.GetMode(quest, progress, GiverId, new List<Quest> { quest }));
        Assert.AreEqual(QuestPanelMode.InProgress, rules.GetMode(quest, progress, "someone else", new List<Quest>()));
    }

    [Test]
    public void TalkQuest_TurnsInAtTheReceiverEvenBeforeTalking()
    {
        Quest quest = MakeQuest(Objective(ObjectiveType.Talk, ReceiverId, 1));
        QuestProgress progress = new QuestProgress(quest);

        Assert.AreEqual(QuestPanelMode.TurnIn, rules.GetMode(quest, progress, ReceiverId, null));
        Assert.AreEqual(QuestPanelMode.InProgress, rules.GetMode(quest, progress, GiverId, new List<Quest> { quest }));
    }

    [Test]
    public void UnfinishedQuest_IsInProgressAtItsGiver()
    {
        Quest quest = MakeQuest(Objective(ObjectiveType.Collect, "feather", 8));
        QuestProgress progress = new QuestProgress(quest);
        progress.objectives[0].CurrentAmount = 3;

        Assert.AreEqual(QuestPanelMode.InProgress, rules.GetMode(quest, progress, GiverId, new List<Quest> { quest }));
        Assert.AreEqual(3, rules.GetCurrentAmount(progress, 0));
        Assert.AreEqual(0, rules.GetCurrentAmount(null, 0));
        Assert.AreEqual(0, rules.GetCurrentAmount(progress, 5));
    }

    [Test]
    public void SlotsNeeded_CountsStartersToAcceptAndRewardsToTurnIn_SkippingEmptyEntries()
    {
        Quest quest = MakeQuest(Objective(ObjectiveType.Kill, "seagull", 1));
        Item item = MakeItem();
        quest.QuestStarter = new[] { item, item, null };
        quest.QuestRewards = new[] { item };

        Assert.AreEqual(2, rules.GetSlotsNeeded(quest, QuestPanelMode.Offer));
        Assert.AreEqual(1, rules.GetSlotsNeeded(quest, QuestPanelMode.TurnIn));
        Assert.AreEqual(0, rules.GetSlotsNeeded(quest, QuestPanelMode.InProgress));
    }

    QuestObjective Objective(ObjectiveType type, string id, int required) =>
        new QuestObjective { type = type, ObjectiveID = id, Description = id, RequiredAmount = required };

    Quest MakeQuest(params QuestObjective[] objectives)
    {
        Quest quest = ScriptableObject.CreateInstance<Quest>();
        quest.Objectives = new List<QuestObjective>(objectives);
        created.Add(quest);
        return quest;
    }

    Item MakeItem()
    {
        Item item = ScriptableObject.CreateInstance<Item>();
        created.Add(item);
        return item;
    }
}
