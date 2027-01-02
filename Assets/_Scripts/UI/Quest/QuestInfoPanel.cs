using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The quest window an NPC opens: the story text, objectives with progress, starter items, rewards
/// with tooltips, and Accept or Turn In. Problems (a full bag, missing items) show on the panel
/// instead of closing it. Refreshes itself while open when quest progress or the player's level changes.
/// </summary>
public class QuestInfoPanel : ThemedElement, IPointerClickHandler
{
    private const string GoldTitle = "Gold";
    private const string GoldBody = "Coins, added to your bag.";
    private const string ExpTitle = "Experience";

    [SerializeField] PlayerQuest playerquests;
    [SerializeField] Player player;
    [SerializeField] Inventory inventory;
    [SerializeField] PlayerStats playerStats;
    [SerializeField] RichTextTheme theme;

    [Header("Text")]
    [Tooltip("The window's title, which shows the quest name.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("The quest giver's name, with the same role and class icons as over their head.")]
    [SerializeField] private TMP_Text giverText;
    [Tooltip("The quest giver's role, class and level.")]
    [SerializeField] private TMP_Text giverDetailText;
    [SerializeField] private NPCPortraitUI giverPortrait;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private ScrollRect descriptionScroll;
    [Tooltip("How fast the story types out, like the dialogue window. Faster than dialogue since stories run longer. 0 shows it at once.")]
    [SerializeField, Min(0f)] private float storyCharactersPerSecond = 90f;
    [Tooltip("Hints and refusals, such as a full bag. Replaces the old Debug.Log messages.")]
    [SerializeField] private TMP_Text messageText;

    [Header("Objectives")]
    [SerializeField] private QuestObjectiveRowUI objectiveTemplate;
    [SerializeField] private Transform objectiveArea;

    [Header("Rewards")]
    [SerializeField] private QuestRewardSlotUI rewardTemplate;
    [SerializeField] private Transform rewardArea;
    [Tooltip("The 'You'll receive' group, shown only before the quest is accepted.")]
    [SerializeField] private GameObject starterGroup;
    [SerializeField] private Transform starterArea;
    [SerializeField] private Sprite goldIcon;
    [SerializeField] private Sprite expIcon;

    [Header("Buttons")]
    [SerializeField] Button acceptButton;
    [SerializeField] private TMP_Text acceptLabel;
    [SerializeField] Button declineButton;
    [SerializeField] private TMP_Text declineLabel;
    [Tooltip("The window's close button. Pressed after accepting or turning in, so the panel closes the same way.")]
    [SerializeField] private Button closeButton;
    [Tooltip("Pulses behind the main button when the quest can be turned in.")]
    [SerializeField] private GameObject turnInGlow;

    [Header("Look")]
    [Tooltip("Played again each time the panel shows a quest.")]
    [SerializeField] private UIStaggerChildren[] replayStaggers;

    private readonly QuestPanelRules rules = new QuestPanelRules();
    private readonly List<QuestObjectiveRowUI> objectiveRows = new List<QuestObjectiveRowUI>();
    private readonly List<QuestRewardSlotUI> rewardSlots = new List<QuestRewardSlotUI>();
    private readonly List<QuestRewardSlotUI> starterSlots = new List<QuestRewardSlotUI>();

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);
    private Color warningColor = new Color(0.9f, 0.3f, 0.3f);
    private Color disabledColor = new Color(0.5f, 0.5f, 0.5f);
    private Color completeColor = new Color(0.5f, 0.84f, 0.5f);

    private Quest currentQuest;
    private NPC currentNPC;
    private QuestRewardSlotUI expSlot;
    private int starterCount;
    // A refused action's reason, kept on screen until the panel shows another quest.
    private string refusal;
    private TextTypewriter storyTypewriter;
    // Refresh runs often (quest progress, level, theme); the story only types out again when it changes.
    private string shownStory;

    private TextTypewriter StoryTypewriter => storyTypewriter ??= new TextTypewriter(descriptionText);

    private void Update() => storyTypewriter?.Tick(Time.unscaledDeltaTime);

    // A click on the window (not on a button) shows the rest of the story at once.
    public void OnPointerClick(PointerEventData eventData) => storyTypewriter?.Finish();

    protected override void OnEnable()
    {
        base.OnEnable();
        if (playerStats != null) playerStats.PlayerLevel.OnValueChanged += OnPlayerLevelChanged;
        else Debug.LogError($"{name}: QuestInfoPanel has no PlayerStats.", this);
        if (playerquests != null) playerquests.OnQuestStateChanged.AddListener(Refresh);
        else Debug.LogError($"{name}: QuestInfoPanel has no PlayerQuest.", this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        storyTypewriter?.Finish();
        if (playerStats != null) playerStats.PlayerLevel.OnValueChanged -= OnPlayerLevelChanged;
        if (playerquests != null) playerquests.OnQuestStateChanged.RemoveListener(Refresh);
    }

    protected override void ApplyTheme(UITheme uiTheme)
    {
        textColor = uiTheme.GetTextColor(UITextColorRole.Primary);
        quietColor = uiTheme.GetTextColor(UITextColorRole.Secondary);
        accentColor = uiTheme.GetTextColor(UITextColorRole.Accent);
        warningColor = uiTheme.GetTextColor(UITextColorRole.Warning);
        disabledColor = uiTheme.GetTextColor(UITextColorRole.Disabled);
        completeColor = uiTheme.GetTextColor(UITextColorRole.Positive);
        Refresh();
    }

    public void UpdateQuestInfo(NPC npc, Quest quest)
    {
        if (npc == null || quest == null)
        {
            Debug.LogError($"{name}: UpdateQuestInfo needs an NPC and a quest.", this);
            return;
        }

        currentNPC = npc;
        currentQuest = quest;
        refusal = null;
        shownStory = null;
        if (titleText != null) titleText.text = quest.QuestName;
        ShowGiver(npc);

        BuildRewards(quest);
        BuildStarters(quest);
        Refresh();
        ScrollDescriptionToTop();
        foreach (UIStaggerChildren stagger in replayStaggers)
        {
            if (stagger != null) stagger.Play();
        }
    }

    // Called by the Accept / Turn In button.
    public void AcceptButton()
    {
        if (currentQuest == null) return;
        QuestProgress progress = FindProgress();
        switch (GetMode(progress))
        {
            case QuestPanelMode.Offer: TryAccept(); break;
            case QuestPanelMode.TurnIn: TryTurnIn(progress); break;
            default: Refuse(progress.IsCompleted ? "Turn this in to the right person." : "Finish every objective first."); break;
        }
    }

    private void TryAccept()
    {
        int needed = rules.GetSlotsNeeded(currentQuest, QuestPanelMode.Offer);
        if (!HasFreeSlots(needed, "accept")) return;
        playerquests.AcceptQuest(currentQuest);
        Close();
    }

    private void TryTurnIn(QuestProgress progress)
    {
        int needed = rules.GetSlotsNeeded(currentQuest, QuestPanelMode.TurnIn);
        if (!HasFreeSlots(needed, "turn in")) return;
        if (!playerquests.HasRequiredItemsForUI(progress))
        {
            Refuse("You no longer have the items this quest needs.");
            ReportInChat($"Can't turn in {currentQuest.QuestName}: you no longer have the items it needs.");
            return;
        }

        if (currentQuest.HasTalkObjective()) playerquests.UpdateObjective(ObjectiveType.Talk, currentNPC.Data.NPC_ID);
        playerquests.TurnInQuest(currentQuest);
        Close();
    }

    /// <param name="action">What was tried, for the chat line: "accept" or "turn in".</param>
    private bool HasFreeSlots(int needed, string action)
    {
        if (inventory == null || inventory.GetFreeSlotCount() >= needed) return true;
        Refuse(SlotMessage(needed));
        ReportInChat($"Can't {action} {currentQuest.QuestName}: your bags are full. {SlotMessage(needed)}");
        return false;
    }

    private void ReportInChat(string message)
    {
        if (inventory != null) inventory.ReportProblem(message);
    }

    private void Refuse(string message)
    {
        refusal = message;
        ShowMessage(message, warningColor);
    }

    private void Close()
    {
        if (closeButton != null) closeButton.onClick.Invoke();
        else Debug.LogError($"{name}: QuestInfoPanel has no close button to press after accepting.", this);
    }

    private void Refresh()
    {
        if (currentQuest == null || currentNPC == null) return;
        QuestProgress progress = FindProgress();
        QuestPanelMode mode = GetMode(progress);

        ShowHeader(mode);
        ShowStory(Format(mode == QuestPanelMode.TurnIn ? currentQuest.Deliver : currentQuest.Instructions));
        ShowObjectives(progress);
        ShowButtons(mode);
        if (starterGroup != null) starterGroup.SetActive(mode == QuestPanelMode.Offer && starterCount > 0);
        RefreshUsable();

        if (refusal != null) ShowMessage(refusal, warningColor);
        else ShowHint(mode, progress);
    }

    // Who the quest is from doesn't change while the panel is open, so it's set once per quest.
    private void ShowGiver(NPC npc)
    {
        NPCData data = npc.Data;
        string npcName = data != null ? data.NPCName : string.Empty;
        if (giverText != null) giverText.text = data != null ? data.GetNameWithIcons() : npcName;
        if (giverDetailText != null) giverDetailText.text = data != null ? $"{data.GetRoleText()} - Lv {data.NPC_Level}" : string.Empty;
        if (giverPortrait != null) giverPortrait.Show(npc, npcName);
    }

    private void ShowHeader(QuestPanelMode mode)
    {
        if (stateText == null) return;

        string state = mode switch
        {
            QuestPanelMode.Offer => "New",
            QuestPanelMode.TurnIn => "Complete!",
            _ => "In Progress",
        };
        stateText.text = currentQuest.LevelRequirment > 0
            ? $"<color=#{ColorUtility.ToHtmlStringRGB(quietColor)}>Req. Lv {currentQuest.LevelRequirment}</color>  {state}"
            : state;
        stateText.color = mode switch
        {
            QuestPanelMode.Offer => accentColor,
            QuestPanelMode.TurnIn => completeColor,
            _ => quietColor,
        };
    }

    private void ShowObjectives(QuestProgress progress)
    {
        List<QuestObjective> objectives = currentQuest.Objectives;
        int count = objectives != null ? objectives.Count : 0;
        for (int i = 0; i < count; i++)
        {
            QuestObjectiveRowUI row = GetRow(i);
            if (row == null) return;
            QuestObjective objective = objectives[i];
            row.SetContent(Format(objective.Description), objective.Description, rules.GetCurrentAmount(progress, i), objective.RequiredAmount, completeColor);
        }
        HideFrom(objectiveRows, count);
    }

    private void ShowButtons(QuestPanelMode mode)
    {
        if (acceptLabel != null)
        {
            acceptLabel.text = mode == QuestPanelMode.Offer ? "Accept" : "Turn In";
            acceptLabel.color = mode == QuestPanelMode.InProgress ? disabledColor : textColor;
        }
        if (declineLabel != null) declineLabel.text = mode == QuestPanelMode.Offer ? "Decline" : "Close";
        if (turnInGlow != null) turnInGlow.SetActive(mode == QuestPanelMode.TurnIn);
    }

    // Warns before the player presses the button, so a full bag is no surprise.
    private void ShowHint(QuestPanelMode mode, QuestProgress progress)
    {
        int needed = rules.GetSlotsNeeded(currentQuest, mode);
        if (needed > 0 && inventory != null && inventory.GetFreeSlotCount() < needed)
        {
            ShowMessage(SlotMessage(needed), warningColor);
            return;
        }
        if (mode == QuestPanelMode.InProgress)
        {
            ShowMessage(progress != null && progress.IsCompleted ? "Turn this in to the right person." : "Finish every objective to turn this in.", quietColor);
            return;
        }
        ShowMessage(string.Empty, quietColor);
    }

    private void ShowMessage(string message, Color color)
    {
        if (messageText == null) return;
        messageText.text = message;
        messageText.color = color;
    }

    private string SlotMessage(int needed) => needed == 1 ? "Needs 1 free bag slot." : $"Needs {needed} free bag slots.";

    private void BuildRewards(Quest quest)
    {
        int index = 0;
        expSlot = null;
        if (quest.expReward > 0)
        {
            expSlot = GetSlot(rewardSlots, rewardArea, index++);
            if (expSlot != null) expSlot.ShowAmount(expIcon, quest.expReward, ExpTitle, string.Empty);
        }
        if (quest.goldReward > 0)
        {
            QuestRewardSlotUI gold = GetSlot(rewardSlots, rewardArea, index++);
            if (gold != null) gold.ShowAmount(goldIcon, quest.goldReward, GoldTitle, GoldBody);
        }
        index = AddItems(quest.QuestRewards, rewardSlots, rewardArea, index);
        HideFrom(rewardSlots, index);
    }

    private void BuildStarters(Quest quest)
    {
        starterCount = AddItems(quest.QuestStarter, starterSlots, starterArea, 0);
        HideFrom(starterSlots, starterCount);
    }

    // Items are rolled once per opening, so the tooltip doesn't change while the panel is open.
    private int AddItems(Item[] items, List<QuestRewardSlotUI> pool, Transform area, int index)
    {
        if (items == null) return index;
        foreach (Item item in items)
        {
            if (item == null || item.ItemStatRules == null) continue;
            QuestRewardSlotUI slot = GetSlot(pool, area, index);
            if (slot == null) return index;
            slot.ShowItem(item.ItemStatRules.BuildItemData(item), Theme != null ? Theme.Items : null);
            index++;
        }
        return index;
    }

    private void RefreshUsable()
    {
        RefreshUsable(rewardSlots);
        RefreshUsable(starterSlots);
    }

    private void RefreshUsable(List<QuestRewardSlotUI> slots)
    {
        foreach (QuestRewardSlotUI slot in slots)
        {
            bool canUse = slot.ItemData == null || !(slot.ItemData.item is Equipment equipment) || playerStats == null || equipment.CanPlayerUse(playerStats);
            slot.SetUsable(canUse, warningColor);
        }
    }

    private void OnPlayerLevelChanged(int oldValue, int newValue) => RefreshUsable();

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

    private QuestObjectiveRowUI GetRow(int index)
    {
        while (objectiveRows.Count <= index)
        {
            if (objectiveTemplate == null || objectiveArea == null)
            {
                Debug.LogError($"{name}: QuestInfoPanel is missing its objective template or area.", this);
                return null;
            }
            objectiveRows.Add(Instantiate(objectiveTemplate, objectiveArea));
        }
        QuestObjectiveRowUI row = objectiveRows[index];
        if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
        return row;
    }

    private QuestRewardSlotUI GetSlot(List<QuestRewardSlotUI> pool, Transform area, int index)
    {
        while (pool.Count <= index)
        {
            if (rewardTemplate == null || area == null)
            {
                Debug.LogError($"{name}: QuestInfoPanel is missing its reward template or area.", this);
                return null;
            }
            QuestRewardSlotUI slot = Instantiate(rewardTemplate, area);
            slot.Hovered += ShowTooltip;
            slot.Unhovered += HideTooltip;
            pool.Add(slot);
        }
        QuestRewardSlotUI pooled = pool[index];
        if (!pooled.gameObject.activeSelf) pooled.gameObject.SetActive(true);
        return pooled;
    }

    private void HideFrom<T>(List<T> pool, int firstHidden) where T : Component
    {
        for (int i = firstHidden; i < pool.Count; i++)
        {
            if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
        }
    }

    private void ShowStory(string story)
    {
        if (descriptionText == null || story == shownStory) return;
        shownStory = story;
        StoryTypewriter.Play(story, storyCharactersPerSecond);
    }

    // Long story text starts at its first line, not wherever the last quest was scrolled to.
    private void ScrollDescriptionToTop()
    {
        if (descriptionScroll == null || descriptionScroll.content == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(descriptionScroll.content);
        descriptionScroll.verticalNormalizedPosition = 1f;
    }

    private QuestProgress FindProgress() => playerquests != null ? playerquests.activeQuests.Find(q => q.quest == currentQuest) : null;

    private QuestPanelMode GetMode(QuestProgress progress)
    {
        NPCData data = currentNPC.Data;
        return rules.GetMode(currentQuest, progress, data != null ? data.NPC_ID : null, data != null ? data.Quests : null);
    }

    private string Format(string text) => theme != null ? theme.FormatQuest(text) : text;
}
