using System;
using UnityEngine;

/// <summary>
/// An NPC marker that follows the player's quests, like the icon over the NPC's head: "!" for a quest
/// to take, "?" to turn one in, and so on. Updates whenever the player's quests change. NPCs with
/// nothing for the player keep their usual icon, or hide if they're only on the map for quests.
/// </summary>
/// <remarks>Local only: reads the local player's quest log, which is already on this machine.</remarks>
public class QuestMarkerLook : IMapMarkerLook, IDisposable
{
    private readonly PlayerQuest questLog;
    private readonly NPCMapInfo info;
    private QuestState state = QuestState.None;

    public QuestMarkerLook(PlayerQuest questLog, NPCMapInfo info)
    {
        this.questLog = questLog;
        this.info = info;
        if (questLog != null) questLog.OnQuestStateChanged.AddListener(Refresh);
        state = ReadState();
    }

    public event Action LookChanged;

    public bool IsHidden => info.IsHiddenWhenIdle && !HasQuest;
    public Sprite Icon => HasQuest && info.QuestIcons != null ? info.QuestIcons.GetQuestStateIcon(state) : null;
    public string Note => state switch
    {
        QuestState.Available => "Quest available",
        QuestState.InProgress => "Quest in progress",
        QuestState.ReadyToTurnIn => "Ready to turn in",
        QuestState.Unavailable => "Quest not available yet",
        _ => "",
    };

    private bool HasQuest => state != QuestState.None && state != QuestState.Completed;

    public void Dispose()
    {
        if (questLog != null) questLog.OnQuestStateChanged.RemoveListener(Refresh);
    }

    private void Refresh()
    {
        QuestState newState = ReadState();
        if (newState == state) return;
        state = newState;
        LookChanged?.Invoke();
    }

    // The same check the NPC's head icon makes (PlayerQuest.GetQuestStateForNpc), on the NPC's prefab.
    private QuestState ReadState()
    {
        if (questLog == null || info.Npc == null || info.Npc.Data == null) return QuestState.None;
        bool hasQuests = info.Npc.Data.Quests != null && info.Npc.Data.Quests.Count > 0;
        if (hasQuests && info.Quest == null) return QuestState.None; // Can't check requirements without it.
        return questLog.GetQuestStateForNpc(info.Npc, info.Quest);
    }
}
