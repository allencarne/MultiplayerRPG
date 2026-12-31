using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The Skill panel: a tab per class, the class's skills along the top (pick one per slot) and its
/// talent line along the bottom. Any class can be viewed; only the player's own can be changed.
/// Picks go to PlayerSkillLoadout, which asks the server. Hovering a node shows the regular
/// tooltip.
/// </summary>
/// <remarks>
/// Remembers the level the panel was last closed at, so options unlocked since then glow as new.
/// That's only a display hint, so it's kept on this machine, not in the server's data.
/// </remarks>
public class SkillPanelUI : MonoBehaviour
{
    const string SeenLevelKey = "SkillPanelSeenLevel";
    const string ChooseHint = "Choose";

    [Header("Player")]
    [SerializeField] PlayerSkillLoadout loadout;
    [SerializeField] PlayerStats stats;
    [Tooltip("Shows the tooltips.")]
    [SerializeField] Player player;

    [Header("Parts")]
    [Tooltip("Inactive tab copied once per class in the catalog.")]
    [SerializeField] ClassTabUI tabTemplate;
    [SerializeField] RectTransform tabRow;
    [SerializeField] SkillRowView skillRow;
    [SerializeField] TalentLineView talentLine;
    [Tooltip("A short line that says why a pick was refused, e.g. during combat. Hidden otherwise.")]
    [SerializeField] TMP_Text noticeText;
    [SerializeField, Min(0.5f)] float noticeSeconds = 2.5f;

    [Header("Animation")]
    [Tooltip("Played again when another class tab is opened, so the new tree pops in like the first.")]
    [SerializeField] UIStaggerChildren[] replayStaggers = new UIStaggerChildren[0];
    [SerializeField] UIAppear[] replayAppears = new UIAppear[0];

    // Kept public and named as before: PlayerEffects listens to it for the power-up effect.
    [HideInInspector] public UnityEvent OnSkillSelected;

    /// <summary>Raised when the panel closes, since closing it clears the "new" glow.</summary>
    public event Action SeenLevelChanged;

    readonly SkillNodeDescriber describer = new SkillNodeDescriber();
    readonly List<ClassTabUI> tabs = new List<ClassTabUI>();
    SkillTreeViewData view;
    SkillTreeNodeStates states;
    ClassDefinition viewedClass;
    SkillTreeNodeUI hoveredNode;
    int seenLevel = -1;
    bool isAwaitingPick;
    SkillTreeNodeUI.NodeKind pendingKind;
    int pendingGroup;
    float noticeHideTime;
    bool isReady;

    /// <summary>True if anything in the player's own class unlocked since the panel was last closed.</summary>
    public bool HasNewUnlocks
    {
        get
        {
            if (!TryGetSeenLevel(out int seen)) return false;
            ClassDefinition own = loadout.CurrentClass;
            return own != null && loadout.Rules.HasNewUnlocks(own.Layout, seen, loadout.Level);
        }
    }

    void Awake()
    {
        isReady = loadout != null && stats != null && tabTemplate != null && tabRow != null && skillRow != null && talentLine != null;
        if (!isReady)
        {
            Debug.LogError($"{name}: SkillPanelUI is missing its loadout, stats, tab template, tab row, skill row or talent line.", this);
            return;
        }
        if (player == null) Debug.LogWarning($"{name}: SkillPanelUI has no Player, so it can't show tooltips.", this);

        states = new SkillTreeNodeStates(loadout.Rules);
        view = new SkillTreeViewData(states);
        CreateTabs();
        skillRow.NodeHovered += HandleNodeHovered;
        skillRow.NodeUnhovered += HandleNodeUnhovered;
        skillRow.NodeClicked += HandleNodeClicked;
        talentLine.NodeHovered += HandleNodeHovered;
        talentLine.NodeUnhovered += HandleNodeUnhovered;
        talentLine.NodeClicked += HandleNodeClicked;
    }

    void OnEnable()
    {
        if (!isReady) return;
        loadout.LoadoutChanged += HandleLoadoutChanged;
        loadout.PickRefused += HandlePickRefused;
        stats.PlayerLevel.OnValueChanged += HandleLevelChanged;

        viewedClass = loadout.CurrentClass;
        hoveredNode = null;
        HideNotice();
        Refresh();
    }

    void OnDisable()
    {
        if (!isReady) return;
        loadout.LoadoutChanged -= HandleLoadoutChanged;
        loadout.PickRefused -= HandlePickRefused;
        stats.PlayerLevel.OnValueChanged -= HandleLevelChanged;
        isAwaitingPick = false;
        if (hoveredNode != null) HideTooltip();
        hoveredNode = null;
        view.ClearSettled();
        MarkSeen();
    }

    void Update()
    {
        if (noticeText != null && noticeText.gameObject.activeSelf && Time.unscaledTime >= noticeHideTime) HideNotice();
    }

    void CreateTabs()
    {
        ClassCatalog catalog = loadout.Catalog;
        if (catalog == null) return;
        foreach (ClassDefinition definition in catalog.Classes)
        {
            if (definition == null) continue;
            ClassTabUI tab = Instantiate(tabTemplate, tabRow);
            tab.name = $"Tab {definition.DisplayName}";
            tab.gameObject.SetActive(true);
            tab.Bind(definition, HandleTabClicked);
            tabs.Add(tab);
        }
    }

    void Refresh()
    {
        ClassDefinition own = loadout.CurrentClass;
        ClassDefinition shown = viewedClass != null ? viewedClass : own;
        if (shown == null) return;

        int level = loadout.Level;
        int seen = TryGetSeenLevel(out int saved) ? saved : level;
        view.Set(shown, loadout.Loadout, level, seen, shown == own);
        skillRow.Show(view);
        talentLine.Show(view);
        foreach (ClassTabUI tab in tabs) tab.SetState(tab.Definition == shown, tab.Definition == own);

        if (hoveredNode != null && hoveredNode.isActiveAndEnabled) ShowTooltip(hoveredNode);
    }

    void HandleTabClicked(ClassDefinition definition)
    {
        bool isNewTab = definition != view.Shown;
        viewedClass = definition;
        Refresh();
        if (isNewTab) ReplayAnimations();
    }

    void ReplayAnimations()
    {
        foreach (UIStaggerChildren stagger in replayStaggers)
        {
            if (stagger != null && stagger.isActiveAndEnabled) stagger.Play();
        }
        foreach (UIAppear appear in replayAppears)
        {
            if (appear != null && appear.isActiveAndEnabled) appear.Play();
        }
    }

    void HandleNodeHovered(SkillTreeNodeUI node)
    {
        hoveredNode = node;
        ShowTooltip(node);
    }

    void HandleNodeUnhovered(SkillTreeNodeUI node)
    {
        if (hoveredNode != node) return;
        hoveredNode = null;
        HideTooltip();
    }

    void HandleNodeClicked(SkillTreeNodeUI node)
    {
        if (node.Kind == SkillTreeNodeUI.NodeKind.Emblem || node.Option < 0) return;
        if (!view.IsOwnClass)
        {
            ShowNotice("Preview only: this isn't your class.");
            return;
        }
        if (node.State == SkillNodeState.Locked)
        {
            ShowNotice($"Unlocks at level {node.UnlockLevel}.");
            return;
        }
        if (!states.CanPick(node.State)) return;

        isAwaitingPick = true;
        pendingKind = node.Kind;
        pendingGroup = node.Group;
        if (node.Kind == SkillTreeNodeUI.NodeKind.Skill) loadout.RequestSkillChoice((ActiveSkillData.SkillType)node.Group, node.Option);
        else loadout.RequestTalentChoice(node.Group, node.Option);
    }

    // A confirmed pick settles its slot, which stops the rest of that slot glowing.
    void HandleLoadoutChanged()
    {
        if (isAwaitingPick)
        {
            isAwaitingPick = false;
            if (pendingKind == SkillTreeNodeUI.NodeKind.Skill) view.SettleSkillSlot(pendingGroup);
            else view.SettleTalentNode(pendingGroup);
            OnSkillSelected?.Invoke();
        }
        Refresh();
    }

    void HandlePickRefused(string reason)
    {
        isAwaitingPick = false;
        ShowNotice(reason);
    }

    void HandleLevelChanged(int oldLevel, int newLevel) => Refresh();

    void ShowTooltip(SkillTreeNodeUI node)
    {
        if (player == null || view.Shown == null) return;
        if (node.Kind == SkillTreeNodeUI.NodeKind.Emblem)
        {
            player.ShowTextToolTip(view.Shown.DisplayName, describer.GetClassBody(view.Shown, view.IsOwnClass), view.Shown.Icon);
        }
        else if (node.Option < 0)
        {
            string slotName = skillRow.GetSlotName(node.Group);
            player.ShowTextToolTip(describer.GetEmptySlotTitle(slotName), describer.GetEmptySlotBody(view.Shown, slotName), null);
        }
        else if (node.Data != null)
        {
            player.ShowSkillToolTip(node.Data, GetChooseHint(node));
        }
        else
        {
            HideTooltip();
        }
    }

    // Only when a click would really pick it, by the same checks as HandleNodeClicked.
    TooltipActionSet GetChooseHint(SkillTreeNodeUI node)
    {
        if (!view.IsOwnClass || node.State == SkillNodeState.Locked || !states.CanPick(node.State)) return default;
        return new TooltipActionSet(new TooltipAction(TooltipControl.LeftClick, ChooseHint));
    }

    void HideTooltip()
    {
        if (player != null) player.HideToolTip();
    }

    void ShowNotice(string message)
    {
        if (noticeText == null) return;
        noticeText.text = message;
        noticeText.gameObject.SetActive(true);
        noticeHideTime = Time.unscaledTime + noticeSeconds;
    }

    void HideNotice()
    {
        if (noticeText != null && noticeText.gameObject.activeSelf) noticeText.gameObject.SetActive(false);
    }

    // The seen level is per character, and starts at the current level the first time, so an
    // existing character doesn't see its whole tree glowing as new after the update.
    bool TryGetSeenLevel(out int seen)
    {
        seen = seenLevel;
        if (seenLevel >= 0) return true;
        if (loadout == null || stats == null || !loadout.IsOwner || !loadout.HasLoadedFor(stats.playerClass)) return false;

        seenLevel = PlayerPrefs.GetInt(SeenKey, -1);
        if (seenLevel < 0) SaveSeenLevel(loadout.Level);
        seen = seenLevel;
        return true;
    }

    void MarkSeen()
    {
        if (TryGetSeenLevel(out int seen) && loadout.Level > seen) SaveSeenLevel(loadout.Level);
        SeenLevelChanged?.Invoke();
    }

    void SaveSeenLevel(int level)
    {
        seenLevel = level;
        PlayerPrefs.SetInt(SeenKey, level);
    }

    string SeenKey => $"{PlayerPrefs.GetInt("SelectedCharacter")}{SeenLevelKey}";
}
