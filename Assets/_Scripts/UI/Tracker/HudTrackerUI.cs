using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The HUD tracker, inspired by GW2's: an Events section for the events around the player and a
/// Quests section for the quests they track. Click a section's heading to fold it, a quest's name
/// to open it in the Journal, or its ✕ to untrack it. One prefab serves both HUDs (the mobile one is
/// a variant with bigger rows); only the copy on the active HUD runs. Redraws on changes, never per frame.
/// Each visible change wakes the background fade, so the dark box shows for a while and then fades.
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
    [Tooltip("Optional. Fades the sections' backgrounds a while after the tracker last changed; woken here when it does.")]
    [SerializeField] private ChatIdleFade backgroundFade;

    private readonly QuestJournalRules rules = new QuestJournalRules();
    private readonly List<TrackerEventEntryUI> eventEntries = new List<TrackerEventEntryUI>();
    private readonly List<TrackerQuestEntryUI> questEntries = new List<TrackerQuestEntryUI>();
    private readonly HashSet<Quest> drawnQuests = new HashSet<Quest>();

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color failColor = new Color(0.9f, 0.3f, 0.3f);
    private Color doneColor = new Color(0.5f, 0.5f, 0.5f);
    private Color eventColor = new Color(1f, 0.76f, 0.28f);
    private Color completeColor = new Color(0.5f, 0.84f, 0.5f);
    private Color flashColor = new Color(1f, 0.93f, 0.74f);
    private bool isFirstDrawPending;
    private int shownRunningEvents;

    protected override void OnEnable()
    {
        isFirstDrawPending = true; // Before base.OnEnable, whose theme pass would otherwise draw too soon.
        base.OnEnable();
        if (playerQuest != null) playerQuest.OnQuestStateChanged.AddListener(RefreshQuests);
        else Debug.LogError($"{name}: HudTrackerUI has no PlayerQuest.", this);
        if (tracking != null) tracking.Changed += RefreshQuests;
        else Debug.LogError($"{name}: HudTrackerUI has no QuestTracking.", this);
        if (nearbyEvents != null) nearbyEvents.Changed += RefreshEvents;
        else Debug.LogError($"{name}: HudTrackerUI has no NearbyEvents.", this);
    }

    // The first draw waits a frame, so every section and entry has run its own OnEnable first:
    // their entrances then play in order, and empty sections can slide away cleanly.
    private void Update()
    {
        if (!isFirstDrawPending) return;
        isFirstDrawPending = false;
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
        eventColor = theme.GetTextColor(UITextColorRole.Caution);
        completeColor = theme.GetTextColor(UITextColorRole.Positive);
        flashColor = theme.GetTextColor(UITextColorRole.Accent);
        foreach (TrackerEventEntryUI entry in eventEntries) entry.SetColors(eventColor, completeColor, failColor, quietColor, flashColor);
        RefreshQuests();
    }

    private void RefreshEvents()
    {
        if (isFirstDrawPending) return;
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
        if (running != shownRunningEvents) WakeBackground();
        shownRunningEvents = running;
    }

    // Each quest keeps its own entry while it's tracked, so an untracked quest's own row slides away
    // instead of every row below it changing text.
    private void RefreshQuests()
    {
        if (!isActiveAndEnabled || isFirstDrawPending || playerQuest == null) return;
        drawnQuests.Clear();
        int lastSibling = -1;
        bool hasNews = false;
        foreach (QuestProgress progress in playerQuest.activeQuests)
        {
            if (!rules.CanTrack(progress) || tracking == null || !tracking.IsTracked(progress.quest)) continue;
            TrackerQuestEntryUI entry = GetQuestEntry(progress.quest);
            if (entry == null) break;
            drawnQuests.Add(progress.quest);
            lastSibling = KeepInOrder(entry.transform, lastSibling);
            DrawQuest(entry, progress);
            if (entry.HasChanged) hasNews = true;
        }
        foreach (TrackerQuestEntryUI entry in questEntries)
        {
            if (!entry.gameObject.activeSelf || entry.IsLeaving || drawnQuests.Contains(entry.Quest)) continue;
            entry.Leave();
            hasNews = true;
        }
        if (questSection != null) questSection.SetCount(drawnQuests.Count);
        // Only visible changes count: theme redraws and other quests' progress leave the background faded.
        if (hasNews) WakeBackground();
    }

    // Moves an entry only when it's above the previous one, so rows sliding away stay where they were.
    private int KeepInOrder(Transform entry, int lastSibling)
    {
        if (entry.GetSiblingIndex() < lastSibling) entry.SetSiblingIndex(lastSibling);
        return entry.GetSiblingIndex();
    }

    private void DrawQuest(TrackerQuestEntryUI entry, QuestProgress progress)
    {
        entry.Begin(progress.quest, progress.quest.QuestName, progress.state == QuestState.ReadyToTurnIn, completeColor, flashColor);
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
            entry.SetColors(eventColor, completeColor, failColor, quietColor, flashColor);
            entry.RunningChanged += CountRunningEvents;
            entry.ProgressMade += WakeBackground;
            eventEntries.Add(entry);
        }
        return eventEntries[index];
    }

    // The quest's own entry if it has one (even one sliding away), else a free one, else a new one.
    private TrackerQuestEntryUI GetQuestEntry(Quest quest)
    {
        TrackerQuestEntryUI free = null;
        foreach (TrackerQuestEntryUI entry in questEntries)
        {
            if (!entry.gameObject.activeSelf)
            {
                if (free == null) free = entry;
            }
            else if (entry.Quest == quest)
            {
                entry.Show();
                return entry;
            }
        }
        if (free == null) free = CreateQuestEntry();
        if (free != null) free.Show();
        return free;
    }

    private TrackerQuestEntryUI CreateQuestEntry()
    {
        if (questTemplate == null || questArea == null)
        {
            Debug.LogError($"{name}: HudTrackerUI is missing its quest template or area.", this);
            return null;
        }
        TrackerQuestEntryUI entry = Instantiate(questTemplate, questArea);
        entry.gameObject.SetActive(false);
        entry.Clicked += OpenInJournal;
        entry.UntrackClicked += Untrack;
        questEntries.Add(entry);
        return entry;
    }

    private void WakeBackground()
    {
        if (backgroundFade != null) backgroundFade.Wake();
    }

    private string Format(string text) => richText != null ? richText.FormatQuest(text) : text;
}
