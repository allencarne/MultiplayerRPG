using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The Skill panel's talent line: the class emblem on the left, then each talent node in a column
/// (single talents as one hexagon, choices as three stacked squares), joined by lines. Lines along
/// the player's picks light up.
/// </summary>
public class TalentLineView : MonoBehaviour
{
    [SerializeField] private SkillTreeNodeUI emblem;
    [Tooltip("Inactive node copied for each talent option.")]
    [SerializeField] private SkillTreeNodeUI nodeTemplate;
    [SerializeField] private RectTransform nodeArea;
    [Tooltip("Inactive line copied for each connection.")]
    [SerializeField] private SkillTreeConnector connectorTemplate;
    [Tooltip("Sits behind the node area, in the same space, so lines pass under nodes.")]
    [SerializeField] private RectTransform connectorArea;
    [Tooltip("Shown after the last node when the class leads to another, e.g. 'Choose a class at level 10'.")]
    [SerializeField] private TMP_Text endCapText;
    [SerializeField] private Sprite singleFrame;
    [SerializeField] private Sprite choiceFrame;

    [Header("Layout (UI pixels from the area's top-left)")]
    [SerializeField] private float emblemX = 18f;
    [SerializeField] private float emblemHalfWidth = 16f;
    [SerializeField] private float centerY = 33f;
    [SerializeField] private float firstColumnX = 58f;
    [SerializeField] private float lastColumnX = 238f;
    [SerializeField] private float maxColumnSpacing = 36f;
    [SerializeField] private float optionSpacing = 18f;
    [SerializeField] private float nodeHalfWidth = 8f;

    private readonly List<SkillTreeNodeUI> nodes = new List<SkillTreeNodeUI>();
    private readonly List<SkillTreeConnector> connectors = new List<SkillTreeConnector>();
    private readonly List<Vector2> previousPoints = new List<Vector2>();
    private readonly List<bool> previousActive = new List<bool>();
    private readonly List<Vector2> currentPoints = new List<Vector2>();
    private readonly List<bool> currentActive = new List<bool>();
    private int usedNodes;
    private int usedConnectors;

    public event Action<SkillTreeNodeUI> NodeHovered;
    public event Action<SkillTreeNodeUI> NodeUnhovered;
    public event Action<SkillTreeNodeUI> NodeClicked;

    public SkillTreeNodeUI Emblem => emblem;

    private void Awake()
    {
        if (emblem == null || nodeTemplate == null || nodeArea == null || connectorTemplate == null || connectorArea == null)
        {
            Debug.LogError($"{name}: TalentLineView is missing its emblem, templates or areas.", this);
            return;
        }
        emblem.Hovered += HandleHovered;
        emblem.Unhovered += HandleUnhovered;
        emblem.Clicked += HandleClicked;
    }

    public void Show(ClassDefinition shown, SkillLoadout loadout, int level, int seenLevel, bool isOwnClass, SkillTreeNodeStates states)
    {
        if (emblem == null || nodeTemplate == null || connectorTemplate == null) return;
        usedNodes = 0;
        usedConnectors = 0;
        ShowEmblem(shown, isOwnClass);

        previousPoints.Clear();
        previousActive.Clear();
        previousPoints.Add(new Vector2(emblemX + emblemHalfWidth, -centerY));
        previousActive.Add(isOwnClass);

        TalentNodeDefinition[] talents = shown.Talents;
        float spacing = talents.Length > 1 ? Mathf.Min(maxColumnSpacing, (lastColumnX - firstColumnX) / (talents.Length - 1)) : 0f;
        for (int node = 0; node < talents.Length; node++)
        {
            ShowColumn(shown, loadout, level, seenLevel, isOwnClass, states, node, Mathf.Round(firstColumnX + node * spacing));
        }

        float endX = talents.Length > 0 ? Mathf.Round(firstColumnX + (talents.Length - 1) * spacing) : emblemX;
        ShowEndCap(shown, endX);
        HideUnused();
    }

    private void ShowEmblem(ClassDefinition shown, bool isOwnClass)
    {
        emblem.SetContent(SkillTreeNodeUI.NodeKind.Emblem, SkillLoadout.None, 0, null, shown.MinLevel, false, null);
        emblem.SetIcon(shown.Icon);
        emblem.SetState(isOwnClass ? SkillNodeState.Equipped : SkillNodeState.Preview, false);
    }

    private void ShowColumn(ClassDefinition shown, SkillLoadout loadout, int level, int seenLevel, bool isOwnClass, SkillTreeNodeStates states, int node, float x)
    {
        TalentOption[] options = shown.Talents[node] != null ? shown.Talents[node].Options : Array.Empty<TalentOption>();
        bool isSingle = options.Length == 1;
        currentPoints.Clear();
        currentActive.Clear();

        for (int option = 0; option < options.Length; option++)
        {
            float y = Mathf.Round(centerY + (option - (options.Length - 1) * 0.5f) * optionSpacing);
            TalentOption talent = options[option];
            SkillTreeNodeUI ui = PlaceNode(x, y);
            ui.SetContent(SkillTreeNodeUI.NodeKind.Talent, node, option, talent?.Passive, talent != null ? talent.UnlockLevel : int.MaxValue, isSingle, isSingle ? singleFrame : choiceFrame);

            SkillNodeState state = states.GetTalentState(shown.Layout, loadout, node, option, level, seenLevel, isOwnClass);
            ui.SetState(state, states.IsGlowing(state));
            bool isActive = state == SkillNodeState.Equipped;

            for (int i = 0; i < previousPoints.Count; i++)
            {
                bool isLit = previousActive[i] && isActive;
                SkillTreeConnector connector = GetConnector();
                connector.SetPoints(previousPoints[i], new Vector2(x - nodeHalfWidth, -y), isLit);
                // Lit lines are drawn last, so the chosen path sits on top where lines meet.
                if (isLit) connector.transform.SetAsLastSibling();
            }
            currentPoints.Add(new Vector2(x + nodeHalfWidth, -y));
            currentActive.Add(isActive);
        }

        if (options.Length == 0) return;
        previousPoints.Clear();
        previousPoints.AddRange(currentPoints);
        previousActive.Clear();
        previousActive.AddRange(currentActive);
    }

    private void ShowEndCap(ClassDefinition shown, float lastX)
    {
        if (endCapText == null) return;
        bool isShown = shown.NextClassLevel > 0;
        if (endCapText.gameObject.activeSelf != isShown) endCapText.gameObject.SetActive(isShown);
        if (!isShown) return;

        endCapText.text = $"Choose a class\nat level {shown.NextClassLevel}";
        RectTransform rect = endCapText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(lastX + nodeHalfWidth + 8f, -centerY);
    }

    private SkillTreeNodeUI PlaceNode(float x, float y)
    {
        while (nodes.Count <= usedNodes)
        {
            SkillTreeNodeUI created = Instantiate(nodeTemplate, nodeArea);
            created.name = $"Talent Node {nodes.Count}";
            created.Hovered += HandleHovered;
            created.Unhovered += HandleUnhovered;
            created.Clicked += HandleClicked;
            nodes.Add(created);
        }

        SkillTreeNodeUI node = nodes[usedNodes++];
        if (!node.gameObject.activeSelf) node.gameObject.SetActive(true);
        RectTransform rect = node.Rect;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -y);
        return node;
    }

    private SkillTreeConnector GetConnector()
    {
        while (connectors.Count <= usedConnectors)
        {
            SkillTreeConnector created = Instantiate(connectorTemplate, connectorArea);
            created.name = $"Talent Line {connectors.Count}";
            connectors.Add(created);
        }

        SkillTreeConnector connector = connectors[usedConnectors++];
        if (!connector.gameObject.activeSelf) connector.gameObject.SetActive(true);
        return connector;
    }

    private void HideUnused()
    {
        for (int i = usedNodes; i < nodes.Count; i++)
        {
            if (nodes[i].gameObject.activeSelf) nodes[i].gameObject.SetActive(false);
        }
        for (int i = usedConnectors; i < connectors.Count; i++)
        {
            if (connectors[i].gameObject.activeSelf) connectors[i].gameObject.SetActive(false);
        }
    }

    private void HandleHovered(SkillTreeNodeUI node) => NodeHovered?.Invoke(node);
    private void HandleUnhovered(SkillTreeNodeUI node) => NodeUnhovered?.Invoke(node);
    private void HandleClicked(SkillTreeNodeUI node) => NodeClicked?.Invoke(node);
}
