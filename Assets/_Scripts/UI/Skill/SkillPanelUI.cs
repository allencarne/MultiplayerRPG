using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The Skill panel: a tab per class, the class's skills along the top (pick one per slot) and its
/// talent line along the bottom. Any class can be viewed; only the player's own can be changed.
/// Picks go to PlayerSkillLoadout, which asks the server. The strip at the bottom describes
/// whatever is hovered or selected.
/// </summary>
/// <remarks>
/// Remembers the level the panel was last closed at, so options unlocked since then glow as new.
/// That's only a display hint, so it's kept on this machine, not in the server's data.
/// </remarks>
public class SkillPanelUI : MonoBehaviour
{
    const string SeenLevelKey = "SkillPanelSeenLevel";

    [Header("Player")]
    [SerializeField] PlayerSkillLoadout loadout;
    [SerializeField] PlayerStats stats;

    [Header("Parts")]
    [Tooltip("Inactive tab copied once per class in the catalog.")]
    [SerializeField] ClassTabUI tabTemplate;
    [SerializeField] RectTransform tabRow;
    [SerializeField] SkillRowView skillRow;
    [SerializeField] TalentLineView talentLine;

    [Header("Info Strip")]
    [SerializeField] TMP_Text infoTitle;
    [SerializeField] TMP_Text infoStatus;
    [SerializeField] TMP_Text infoDescription;

    // Kept public and named as before: PlayerEffects listens to it for the power-up effect.
    [HideInInspector] public UnityEvent OnSkillSelected;

    /// <summary>Raised when the panel closes, since closing it clears the "new" glow.</summary>
    public event Action SeenLevelChanged;

    readonly SkillNodeDescriber describer = new SkillNodeDescriber();
    readonly List<ClassTabUI> tabs = new List<ClassTabUI>();
    SkillTreeNodeStates states;
    ClassDefinition viewedClass;
    ClassDefinition shownClass;
    bool isOwnView;
    SkillTreeNodeUI hoveredNode;
    int seenLevel = -1;
    bool isAwaitingPick;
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

        states = new SkillTreeNodeStates(loadout.Rules);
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
        Refresh();
    }

    void OnDisable()
    {
        if (!isReady) return;
        loadout.LoadoutChanged -= HandleLoadoutChanged;
        loadout.PickRefused -= HandlePickRefused;
        stats.PlayerLevel.OnValueChanged -= HandleLevelChanged;
        isAwaitingPick = false;
        MarkSeen();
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
        shownClass = viewedClass != null ? viewedClass : own;
        if (shownClass == null)
        {
            ShowInfo("Skills", "Loading your class...", string.Empty);
            return;
        }

        isOwnView = shownClass == own;
        int level = loadout.Level;
        int seen = TryGetSeenLevel(out int saved) ? saved : level;
        skillRow.Show(shownClass, loadout.Loadout, level, seen, isOwnView, states);
        talentLine.Show(shownClass, loadout.Loadout, level, seen, isOwnView, states);

        foreach (ClassTabUI tab in tabs) tab.SetState(tab.Definition == shownClass, tab.Definition == own);

        if (hoveredNode != null && hoveredNode.isActiveAndEnabled) ShowNodeInfo(hoveredNode);
        else ShowClassInfo();
    }

    void HandleTabClicked(ClassDefinition definition)
    {
        viewedClass = definition;
        hoveredNode = null;
        Refresh();
    }

    void HandleNodeHovered(SkillTreeNodeUI node)
    {
        hoveredNode = node;
        ShowNodeInfo(node);
    }

    void HandleNodeUnhovered(SkillTreeNodeUI node)
    {
        if (hoveredNode != node) return;
        hoveredNode = null;
        if (shownClass != null) ShowClassInfo();
    }

    void HandleNodeClicked(SkillTreeNodeUI node)
    {
        if (node.Kind == SkillTreeNodeUI.NodeKind.Emblem) return;
        if (!isOwnView)
        {
            SetStatus("Preview only: this isn't your class.");
            return;
        }
        if (!states.CanPick(node.State)) return;

        isAwaitingPick = true;
        if (node.Kind == SkillTreeNodeUI.NodeKind.Skill) loadout.RequestSkillChoice((ActiveSkillData.SkillType)node.Group, node.Option);
        else loadout.RequestTalentChoice(node.Group, node.Option);
    }

    void HandleLoadoutChanged()
    {
        if (isAwaitingPick)
        {
            isAwaitingPick = false;
            OnSkillSelected?.Invoke();
        }
        Refresh();
    }

    void HandlePickRefused(string reason)
    {
        isAwaitingPick = false;
        SetStatus(reason);
    }

    void HandleLevelChanged(int oldLevel, int newLevel) => Refresh();

    void ShowClassInfo()
    {
        ShowInfo(shownClass.DisplayName, describer.GetClassStatus(shownClass, isOwnView), shownClass.Description);
    }

    void ShowNodeInfo(SkillTreeNodeUI node)
    {
        if (node.Kind == SkillTreeNodeUI.NodeKind.Emblem)
        {
            ShowClassInfo();
            return;
        }
        if (node.Option < 0)
        {
            string slotName = skillRow.GetSlotName(node.Group);
            ShowInfo($"No {slotName} skill", describer.GetEmptySlotStatus(shownClass, slotName), string.Empty);
            return;
        }

        string title = node.Data != null ? node.Data.Name : "Missing skill";
        ShowInfo(title, describer.GetStatus(node.Kind, node.State, node.UnlockLevel, node.IsSingleTalent), describer.GetDescription(node.Data));
    }

    void ShowInfo(string title, string status, string description)
    {
        if (infoTitle != null) infoTitle.text = title;
        SetStatus(status);
        if (infoDescription != null) infoDescription.text = description;
    }

    void SetStatus(string status)
    {
        if (infoStatus != null) infoStatus.text = status;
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
