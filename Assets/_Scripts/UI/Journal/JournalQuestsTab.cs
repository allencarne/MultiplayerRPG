using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Journal's Quests tab. On the left, every quest the player can see, grouped into In Progress,
/// Ready to Turn In, Available and Completed (each group opens and closes). On the right, the chosen
/// quest's story, objectives and rewards (with tooltips), and a Track / Untrack button for the HUD
/// tracker. Rebuilds itself while open when quest progress, the player's level or tracking changes.
/// </summary>
public class JournalQuestsTab : ThemedElement
{
    private const string GoldTitle = "Gold";
    private const string GoldBody = "Coins, added to your bag.";
    private const string ExpTitle = "Experience";
    private const string EmptyMessage = "No quests yet.\nLook for villagers with a quest marker.";

    // Indexed by JournalQuestGroup; Locked quests come after these and aren't shown.
    private readonly string[] groupTitles = { "In Progress", "Ready to Turn In", "Available", "Completed" };

    [Header("Player")]
    [SerializeField] private Player player;
    [SerializeField] private PlayerQuest playerQuest;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private QuestTracking tracking;
    [SerializeField] private QuestList questList;
    [SerializeField] private RichTextTheme richText;

    [Header("List")]
    [SerializeField] private RectTransform listContent;
    [SerializeField] private JournalGroupHeaderUI groupTemplate;
    [SerializeField] private JournalQuestRowUI rowTemplate;

    [Header("Details")]
    [SerializeField] private GameObject details;
    [SerializeField] private TMP_Text emptyText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text giverText;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private ScrollRect descriptionScroll;
    [SerializeField] private QuestObjectiveRowUI objectiveTemplate;
    [SerializeField] private Transform objectiveArea;
    [SerializeField] private QuestRewardSlotUI rewardTemplate;
    [SerializeField] private Transform rewardArea;
    [SerializeField] private Sprite goldIcon;
    [SerializeField] private Sprite expIcon;
    [Tooltip("A line under the rewards, such as \"Return to Chief Kahu to turn this in.\"")]
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Button trackButton;
    [SerializeField] private TMP_Text trackLabel;

    [Header("Juice (optional)")]
    [Tooltip("Replayed when a different quest is picked.")]
    [SerializeField] private UIAppear detailsAppear;
    [SerializeField] private UIStaggerChildren objectiveStagger;
    [SerializeField] private UIStaggerChildren rewardStagger;
    [SerializeField] private UIPunch trackPunch;
    [Tooltip("Seconds between one newly shown row sliding in and the next.")]
    [SerializeField] private float rowStagger = 0.025f;

    private readonly QuestJournalRules rules = new QuestJournalRules();
    private readonly QuestPanelRules panelRules = new QuestPanelRules();
    private readonly bool[] isGroupOpen = { true, true, true, false };
    private readonly JournalGroupHeaderUI[] headers = new JournalGroupHeaderUI[4];
    private readonly List<Quest>[] grouped = { new List<Quest>(), new List<Quest>(), new List<Quest>(), new List<Quest>() };
    private readonly List<JournalQuestRowUI> rows = new List<JournalQuestRowUI>();
    private readonly List<QuestObjectiveRowUI> objectiveRows = new List<QuestObjectiveRowUI>();
    private readonly List<QuestRewardSlotUI> rewardSlots = new List<QuestRewardSlotUI>();

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);
    private Color warningColor = new Color(0.9f, 0.3f, 0.3f);
    private Color disabledColor = new Color(0.5f, 0.5f, 0.5f);
    private Color completeColor = new Color(0.5f, 0.84f, 0.5f);

    private Quest selected;
    private Quest storyShownFor;
    private Quest rewardsShownFor;
    private Quest detailsShownFor;
    private QuestRewardSlotUI expSlot;
    private int newlyShownRows;

    private void Awake()
    {
        if (trackButton != null) trackButton.onClick.AddListener(ToggleTracked);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (playerQuest != null) playerQuest.OnQuestStateChanged.AddListener(Rebuild);
        if (playerStats != null) playerStats.PlayerLevel.OnValueChanged += OnPlayerLevelChanged;
        if (tracking != null) tracking.Changed += Rebuild;
        Rebuild();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (playerQuest != null) playerQuest.OnQuestStateChanged.RemoveListener(Rebuild);
        if (playerStats != null) playerStats.PlayerLevel.OnValueChanged -= OnPlayerLevelChanged;
        if (tracking != null) tracking.Changed -= Rebuild;
    }

    protected override void ApplyTheme(UITheme theme)
    {
        textColor = theme.GetTextColor(UITextColorRole.Primary);
        quietColor = theme.GetTextColor(UITextColorRole.Secondary);
        accentColor = theme.GetTextColor(UITextColorRole.Accent);
        warningColor = theme.GetTextColor(UITextColorRole.Warning);
        disabledColor = theme.GetTextColor(UITextColorRole.Disabled);
        completeColor = theme.GetTextColor(UITextColorRole.Positive);
        Rebuild();
    }

    /// <summary>Selects a quest and opens its group, for the HUD tracker's click-through.</summary>
    public void Select(Quest quest)
    {
        selected = quest;
        if (quest != null && playerQuest != null)
        {
            int group = (int)GetGroup(quest);
            if (group < isGroupOpen.Length) isGroupOpen[group] = true;
        }
        Rebuild();
    }

    private void Rebuild()
    {
        if (!isActiveAndEnabled) return;
        if (playerQuest == null || questList == null || questList.QuestDatabase == null)
        {
            Debug.LogError($"{name}: JournalQuestsTab is missing its PlayerQuest or QuestList.", this);
            return;
        }
        SortIntoGroups();
        KeepSelectionVisible();
        DrawList();
        ShowDetails();
    }

    private void SortIntoGroups()
    {
        foreach (List<Quest> group in grouped) group.Clear();
        foreach (Quest quest in questList.QuestDatabase)
        {
            if (quest == null) continue;
            int group = (int)GetGroup(quest);
            if (group < grouped.Length) grouped[group].Add(quest);
        }
    }

    private void KeepSelectionVisible()
    {
        if (selected != null && (int)GetGroup(selected) < grouped.Length) return;
        selected = null;
        foreach (List<Quest> group in grouped)
        {
            if (group.Count == 0) continue;
            selected = group[0];
            return;
        }
    }

    // Headers and rows share one list, put in order by sibling index.
    private void DrawList()
    {
        int sibling = 0;
        int rowIndex = 0;
        newlyShownRows = 0;
        for (int group = 0; group < grouped.Length; group++)
        {
            JournalGroupHeaderUI header = GetHeader(group);
            if (header == null) return;
            int count = grouped[group].Count;
            SetActive(header.gameObject, count > 0);
            if (count == 0) continue;

            header.Show((JournalQuestGroup)group, groupTitles[group], count, isGroupOpen[group]);
            header.transform.SetSiblingIndex(sibling++);
            if (!isGroupOpen[group]) continue;

            foreach (Quest quest in grouped[group])
            {
                JournalQuestRowUI row = GetRow(rowIndex++);
                if (row == null) return;
                row.Show(quest, IsTrackable(group) && IsTracked(quest), quest == selected, GetRowColor(group));
                row.transform.SetSiblingIndex(sibling++);
            }
        }
        HideFrom(rows, rowIndex);
    }

    private void ShowDetails()
    {
        bool hasQuest = selected != null;
        SetActive(details, hasQuest);
        if (emptyText != null)
        {
            SetActive(emptyText.gameObject, !hasQuest);
            emptyText.text = EmptyMessage;
        }
        if (!hasQuest) return;

        QuestProgress progress = FindProgress(selected);
        JournalQuestGroup group = GetGroup(selected);
        ShowHeader(group);
        ShowStory();
        ShowObjectives(progress, group);
        ShowRewards();
        ShowFooter(group);
        if (detailsShownFor == selected) return;
        detailsShownFor = selected;
        PlayDetailsEntrance();
    }

    // Only for a newly picked quest; refreshes of the same quest shouldn't make the page jump.
    private void PlayDetailsEntrance()
    {
        if (detailsAppear != null && detailsAppear.isActiveAndEnabled) detailsAppear.Play();
        if (objectiveStagger != null && objectiveStagger.isActiveAndEnabled) objectiveStagger.Play();
        if (rewardStagger != null && rewardStagger.isActiveAndEnabled) rewardStagger.Play();
    }

    private void ShowHeader(JournalQuestGroup group)
    {
        if (titleText != null) titleText.text = selected.QuestName;
        if (levelText != null) levelText.text = selected.LevelRequirment > 0 ? $"Req. Lv {selected.LevelRequirment}" : string.Empty;
        string giver = rules.GetGiverName(selected);
        if (giverText != null) giverText.text = string.IsNullOrEmpty(giver) ? string.Empty : $"From {giver}";
        if (stateText == null) return;
        stateText.text = group switch
        {
            JournalQuestGroup.ReadyToTurnIn => "Complete!",
            JournalQuestGroup.Available => "Available",
            JournalQuestGroup.Completed => "Turned In",
            _ => "In Progress",
        };
        stateText.color = group switch
        {
            JournalQuestGroup.ReadyToTurnIn => completeColor,
            JournalQuestGroup.Available => accentColor,
            JournalQuestGroup.Completed => disabledColor,
            _ => quietColor,
        };
    }

    // Long stories start at their first line when a different quest is picked, not on every refresh.
    private void ShowStory()
    {
        if (descriptionText == null || storyShownFor == selected) return;
        storyShownFor = selected;
        descriptionText.text = Format(selected.Instructions);
        if (descriptionScroll == null || descriptionScroll.content == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(descriptionScroll.content);
        descriptionScroll.verticalNormalizedPosition = 1f;
    }

    private void ShowObjectives(QuestProgress progress, JournalQuestGroup group)
    {
        List<QuestObjective> objectives = selected.Objectives;
        int count = objectives != null ? objectives.Count : 0;
        for (int i = 0; i < count; i++)
        {
            QuestObjectiveRowUI row = GetObjectiveRow(i);
            if (row == null) return;
            QuestObjective objective = objectives[i];
            int current = group == JournalQuestGroup.Completed ? objective.RequiredAmount : panelRules.GetCurrentAmount(progress, i);
            row.SetContent(Format(objective.Description), objective.Description, current, objective.RequiredAmount, completeColor);
        }
        HideFrom(objectiveRows, count);
    }

    // Item rewards are rolled once per quest picked, so their tooltips don't change on every refresh.
    private void ShowRewards()
    {
        if (rewardsShownFor != selected)
        {
            rewardsShownFor = selected;
            BuildRewards(selected);
        }
        foreach (QuestRewardSlotUI slot in rewardSlots)
        {
            bool canUse = slot.ItemData == null || !(slot.ItemData.item is Equipment equipment) || playerStats == null || equipment.CanPlayerUse(playerStats);
            slot.SetUsable(canUse, warningColor);
        }
    }

    private void BuildRewards(Quest quest)
    {
        int index = 0;
        expSlot = null;
        if (quest.expReward > 0)
        {
            expSlot = GetRewardSlot(index++);
            if (expSlot != null) expSlot.ShowAmount(expIcon, quest.expReward, ExpTitle, string.Empty);
        }
        if (quest.goldReward > 0)
        {
            QuestRewardSlotUI gold = GetRewardSlot(index++);
            if (gold != null) gold.ShowAmount(goldIcon, quest.goldReward, GoldTitle, GoldBody);
        }
        if (quest.QuestRewards != null)
        {
            foreach (Item item in quest.QuestRewards)
            {
                if (item == null || item.ItemStatRules == null) continue;
                QuestRewardSlotUI slot = GetRewardSlot(index++);
                if (slot == null) break;
                slot.ShowItem(item.ItemStatRules.BuildItemData(item), Theme != null ? Theme.Items : null);
            }
        }
        HideFrom(rewardSlots, index);
    }

    private void ShowFooter(JournalQuestGroup group)
    {
        string giver = rules.GetGiverName(selected);
        if (hintText != null)
        {
            hintText.text = group switch
            {
                JournalQuestGroup.ReadyToTurnIn => rules.GetTurnInLine(selected),
                JournalQuestGroup.Available => string.IsNullOrEmpty(giver) ? "Ready to start." : $"Talk to {giver} to start.",
                _ => string.Empty,
            };
            hintText.color = group == JournalQuestGroup.ReadyToTurnIn ? completeColor : quietColor;
        }
        if (trackButton == null) return;
        bool canTrack = IsTrackable((int)group);
        SetActive(trackButton.gameObject, canTrack);
        if (canTrack && trackLabel != null) trackLabel.text = IsTracked(selected) ? "Untrack" : "Track";
    }

    private void ToggleTracked()
    {
        if (selected == null || tracking == null) return;
        tracking.SetTracked(selected, !tracking.IsTracked(selected));
        if (trackPunch != null) trackPunch.Play();
    }

    private void OnRowClicked(Quest quest)
    {
        selected = quest;
        Rebuild();
    }

    private void OnHeaderClicked(JournalQuestGroup group)
    {
        isGroupOpen[(int)group] = !isGroupOpen[(int)group];
        Rebuild();
    }

    private void OnPlayerLevelChanged(int oldValue, int newValue) => Rebuild();

    private void ShowTooltip(QuestRewardSlotUI slot)
    {
        if (player == null) return;
        if (slot.ItemData != null)
        {
            player.ShowToolTip(slot.ItemData);
            return;
        }
        if (slot == expSlot) slot.SetBody(GetExpBody());
        player.ShowTextToolTip(slot.Title, slot.Body, slot.IconSprite);
    }

    private void HideTooltip(QuestRewardSlotUI slot)
    {
        if (player != null) player.HideToolTip();
    }

    private string GetExpBody()
    {
        if (playerStats == null) return "Experience for finishing this quest.";
        int current = Mathf.FloorToInt(playerStats.CurrentExperience.Value);
        int required = Mathf.FloorToInt(playerStats.RequiredExperience.Value);
        return $"Experience for finishing this quest.\nYou have {current}/{required} toward level {playerStats.PlayerLevel.Value + 1}.";
    }

    private JournalQuestGroup GetGroup(Quest quest)
    {
        int level = playerStats != null ? playerStats.PlayerLevel.Value : 1;
        return rules.GetGroup(quest, FindProgress(quest), level, playerQuest.activeQuests);
    }

    private QuestProgress FindProgress(Quest quest)
    {
        foreach (QuestProgress progress in playerQuest.activeQuests)
        {
            if (progress != null && progress.quest == quest) return progress;
        }
        return null;
    }

    private bool IsTrackable(int group) => group == (int)JournalQuestGroup.InProgress || group == (int)JournalQuestGroup.ReadyToTurnIn;

    private bool IsTracked(Quest quest) => tracking != null && tracking.IsTracked(quest);

    private Color GetRowColor(int group) => group switch
    {
        (int)JournalQuestGroup.ReadyToTurnIn => completeColor,
        (int)JournalQuestGroup.Completed => disabledColor,
        _ => textColor,
    };

    private JournalGroupHeaderUI GetHeader(int group)
    {
        if (headers[group] != null) return headers[group];
        if (groupTemplate == null || listContent == null)
        {
            Debug.LogError($"{name}: JournalQuestsTab is missing its group template or list content.", this);
            return null;
        }
        headers[group] = Instantiate(groupTemplate, listContent);
        headers[group].Clicked += OnHeaderClicked;
        return headers[group];
    }

    private JournalQuestRowUI GetRow(int index)
    {
        while (rows.Count <= index)
        {
            if (rowTemplate == null || listContent == null)
            {
                Debug.LogError($"{name}: JournalQuestsTab is missing its row template or list content.", this);
                return null;
            }
            JournalQuestRowUI row = Instantiate(rowTemplate, listContent);
            row.gameObject.SetActive(false);
            row.Clicked += OnRowClicked;
            rows.Add(row);
        }
        JournalQuestRowUI shown = rows[index];
        if (shown.gameObject.activeSelf) return shown;
        // Rows that appear together (a group opening, the first draw) cascade in from the top.
        shown.gameObject.SetActive(true);
        shown.PlayAppear(newlyShownRows++ * rowStagger);
        return shown;
    }

    private QuestObjectiveRowUI GetObjectiveRow(int index)
    {
        while (objectiveRows.Count <= index)
        {
            if (objectiveTemplate == null || objectiveArea == null)
            {
                Debug.LogError($"{name}: JournalQuestsTab is missing its objective template or area.", this);
                return null;
            }
            objectiveRows.Add(Instantiate(objectiveTemplate, objectiveArea));
        }
        SetActive(objectiveRows[index].gameObject, true);
        return objectiveRows[index];
    }

    private QuestRewardSlotUI GetRewardSlot(int index)
    {
        while (rewardSlots.Count <= index)
        {
            if (rewardTemplate == null || rewardArea == null)
            {
                Debug.LogError($"{name}: JournalQuestsTab is missing its reward template or area.", this);
                return null;
            }
            QuestRewardSlotUI slot = Instantiate(rewardTemplate, rewardArea);
            slot.Hovered += ShowTooltip;
            slot.Unhovered += HideTooltip;
            rewardSlots.Add(slot);
        }
        SetActive(rewardSlots[index].gameObject, true);
        return rewardSlots[index];
    }

    private void HideFrom<T>(List<T> pool, int firstHidden) where T : Component
    {
        for (int i = firstHidden; i < pool.Count; i++) SetActive(pool[i].gameObject, false);
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive) target.SetActive(isActive);
    }

    private string Format(string text) => richText != null ? richText.FormatQuest(text) : text;
}
