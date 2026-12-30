using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The HUD tracker, inspired by GW2's: an Events section for the events around the player and a
/// Quests section for the quests they track. Click a section's heading to fold it, a quest's name
/// to open it in the Journal, or its ✕ to untrack it. One prefab serves both HUDs (the mobile one is
/// a variant with bigger rows); only the copy on the active HUD runs. Redraws on changes, never per frame.
/// </summary>
public class HudTrackerUI : ThemedElement
{
    [Header("Player")]
    [SerializeField] private PlayerQuest playerQuest;
    [SerializeField] private QuestTracking tracking;
    [SerializeField] private NearbyEvents nearbyEvents;
    [SerializeField] private JournalPanelUI journal;
    [SerializeField] private RichTextTheme richText;

    [Header("Sections")]
    [SerializeField] private TrackerSectionUI eventSection;
    [SerializeField] private Transform eventArea;
    [SerializeField] private TrackerEventEntryUI eventTemplate;
    [SerializeField] private TrackerSectionUI questSection;
    [SerializeField] private Transform questArea;
    [SerializeField] private TrackerQuestEntryUI questTemplate;

    [Header("Look")]
    [SerializeField] private Color eventColor = new Color(0.91f, 0.57f, 0.23f);
    [SerializeField] private Color completeColor = new Color(0.5f, 0.84f, 0.5f);

    private readonly QuestJournalRules rules = new QuestJournalRules();
    private readonly List<TrackerEventEntryUI> eventEntries = new List<TrackerEventEntryUI>();
    private readonly List<TrackerQuestEntryUI> questEntries = new List<TrackerQuestEntryUI>();

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color failColor = new Color(0.9f, 0.3f, 0.3f);
    private Color doneColor = new Color(0.5f, 0.5f, 0.5f);

    protected override void OnEnable()
    {
        base.OnEnable();
        if (playerQuest != null) playerQuest.OnQuestStateChanged.AddListener(RefreshQuests);
        else Debug.LogError($"{name}: HudTrackerUI has no PlayerQuest.", this);
        if (tracking != null) tracking.Changed += RefreshQuests;
        else Debug.LogError($"{name}: HudTrackerUI has no QuestTracking.", this);
        if (nearbyEvents != null) nearbyEvents.Changed += RefreshEvents;
        else Debug.LogError($"{name}: HudTrackerUI has no NearbyEvents.", this);
        RefreshEvents();
        RefreshQuests();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (playerQuest != null) playerQuest.OnQuestStateChanged.RemoveListener(RefreshQuests);
        if (tracking != null) tracking.Changed -= RefreshQuests;
        if (nearbyEvents != null) nearbyEvents.Changed -= RefreshEvents;
        foreach (TrackerEventEntryUI entry in eventEntries) entry.Unbind();
    }

    protected override void ApplyTheme(UITheme theme)
    {
        textColor = theme.GetTextColor(UITextColorRole.Primary);
        quietColor = theme.GetTextColor(UITextColorRole.Secondary);
        failColor = theme.GetTextColor(UITextColorRole.Warning);
        doneColor = theme.GetTextColor(UITextColorRole.Disabled);
        foreach (TrackerEventEntryUI entry in eventEntries) entry.SetColors(eventColor, completeColor, failColor, quietColor);
        RefreshQuests();
    }

    private void RefreshEvents()
    {
        int count = 0;
        if (nearbyEvents != null)
        {
            foreach (Totem totem in nearbyEvents.Totems)
            {
                if (totem == null) continue;
                TrackerEventEntryUI entry = GetEventEntry(count++);
                if (entry == null) break;
                entry.Bind(totem);
            }
        }
        for (int i = count; i < eventEntries.Count; i++) eventEntries[i].Unbind();
        CountRunningEvents();
    }

    // Totems nearby whose event hasn't started stay bound but hidden, and aren't counted.
    private void CountRunningEvents()
    {
        int running = 0;
        foreach (TrackerEventEntryUI entry in eventEntries)
        {
            if (entry.IsRunning) running++;
        }
        if (eventSection != null) eventSection.SetCount(running);
    }

    private void RefreshQuests()
    {
        if (!isActiveAndEnabled || playerQuest == null) return;
        int count = 0;
        foreach (QuestProgress progress in playerQuest.activeQuests)
        {
            if (!rules.CanTrack(progress) || tracking == null || !tracking.IsTracked(progress.quest)) continue;
            TrackerQuestEntryUI entry = GetQuestEntry(count++);
            if (entry == null) break;
            DrawQuest(entry, progress);
        }
        for (int i = count; i < questEntries.Count; i++)
        {
            if (questEntries[i].gameObject.activeSelf) questEntries[i].gameObject.SetActive(false);
        }
        if (questSection != null) questSection.SetCount(count);
    }

    private void DrawQuest(TrackerQuestEntryUI entry, QuestProgress progress)
    {
        entry.Begin(progress.quest, progress.quest.QuestName);
        if (progress.state == QuestState.ReadyToTurnIn)
        {
            entry.AddLine(rules.GetTurnInLine(progress.quest), completeColor);
            entry.EndLines();
            return;
        }
        foreach (QuestObjective objective in progress.objectives)
        {
            if (objective == null) continue;
            bool isDone = objective.IsCompleted;
            string count = objective.RequiredAmount > 1 ? $" {Mathf.Min(objective.CurrentAmount, objective.RequiredAmount)}/{objective.RequiredAmount}" : string.Empty;
            string line = isDone ? $"<s>{objective.Description}{count}</s>" : $"{Format(objective.Description)}{count}";
            entry.AddLine(line, isDone ? doneColor : textColor);
        }
        entry.EndLines();
    }

    private void OpenInJournal(Quest quest)
    {
        if (journal != null) journal.OpenToQuest(quest);
        else Debug.LogError($"{name}: HudTrackerUI has no Journal to open.", this);
    }

    private void Untrack(Quest quest)
    {
        if (tracking != null) tracking.SetTracked(quest, false);
    }

    private TrackerEventEntryUI GetEventEntry(int index)
    {
        while (eventEntries.Count <= index)
        {
            if (eventTemplate == null || eventArea == null)
            {
                Debug.LogError($"{name}: HudTrackerUI is missing its event template or area.", this);
                return null;
            }
            TrackerEventEntryUI entry = Instantiate(eventTemplate, eventArea);
            entry.SetColors(eventColor, completeColor, failColor, quietColor);
            entry.RunningChanged += CountRunningEvents;
            eventEntries.Add(entry);
        }
        return eventEntries[index];
    }

    private TrackerQuestEntryUI GetQuestEntry(int index)
    {
        while (questEntries.Count <= index)
        {
            if (questTemplate == null || questArea == null)
            {
                Debug.LogError($"{name}: HudTrackerUI is missing its quest template or area.", this);
                return null;
            }
            TrackerQuestEntryUI entry = Instantiate(questTemplate, questArea);
            entry.Clicked += OpenInJournal;
            entry.UntrackClicked += Untrack;
            questEntries.Add(entry);
        }
        TrackerQuestEntryUI pooled = questEntries[index];
        if (!pooled.gameObject.activeSelf) pooled.gameObject.SetActive(true);
        return pooled;
    }

    private string Format(string text) => richText != null ? richText.FormatQuest(text) : text;
}
