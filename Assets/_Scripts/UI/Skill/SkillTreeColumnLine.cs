using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Lays out a row of the Skill panel as columns of options centred on one line, joins each column
/// to the next with lines, and writes the column's unlock level underneath. Lines between two
/// active options light up, so the player's path stands out. Used by both the skill row and the
/// talent line, so the two look the same.
/// </summary>
/// <remarks>
/// Call Begin, then per column PlaceOption and ConnectOption for each option and EndColumn, then End.
/// Nodes, lines and labels are pooled and reused between refreshes.
/// </remarks>
public class SkillTreeColumnLine : MonoBehaviour
{
    [Tooltip("Inactive node copied for each option.")]
    [SerializeField] private SkillTreeNodeUI nodeTemplate;
    [SerializeField] private RectTransform nodeArea;
    [Tooltip("Inactive line copied for each connection.")]
    [SerializeField] private SkillTreeConnector connectorTemplate;
    [Tooltip("Sits behind the node area, in the same space, so lines pass under nodes.")]
    [SerializeField] private RectTransform connectorArea;
    [Tooltip("Inactive text copied under each column for its unlock level.")]
    [SerializeField] private TMP_Text levelLabelTemplate;

    [Header("Layout (UI pixels from the area's top-left)")]
    [SerializeField] private float centerY = 38f;
    [SerializeField] private float optionSpacing = 18f;
    [SerializeField] private float nodeHalfWidth = 8f;
    [SerializeField] private float levelLabelY = 66f;

    private readonly List<SkillTreeNodeUI> nodes = new List<SkillTreeNodeUI>();
    private readonly List<SkillTreeConnector> connectors = new List<SkillTreeConnector>();
    private readonly List<TMP_Text> labels = new List<TMP_Text>();
    private readonly List<Vector2> previousPoints = new List<Vector2>();
    private readonly List<bool> previousActive = new List<bool>();
    private readonly List<Vector2> currentPoints = new List<Vector2>();
    private readonly List<bool> currentActive = new List<bool>();
    private int usedNodes;
    private int usedConnectors;
    private int usedLabels;

    public event Action<SkillTreeNodeUI> NodeHovered;
    public event Action<SkillTreeNodeUI> NodeUnhovered;
    public event Action<SkillTreeNodeUI> NodeClicked;

    public float CenterY => centerY;
    public float NodeHalfWidth => nodeHalfWidth;

    private void Awake()
    {
        if (nodeTemplate == null || nodeArea == null || connectorTemplate == null || connectorArea == null)
        {
            Debug.LogError($"{name}: SkillTreeColumnLine is missing its templates or areas.", this);
        }
    }

    public void Begin()
    {
        usedNodes = 0;
        usedConnectors = 0;
        usedLabels = 0;
        previousPoints.Clear();
        previousActive.Clear();
        currentPoints.Clear();
        currentActive.Clear();
    }

    /// <summary>Adds a starting point (such as the class emblem's right edge) that the first column joins to.</summary>
    public void StartFrom(Vector2 point, bool isActive)
    {
        previousPoints.Add(point);
        previousActive.Add(isActive);
    }

    /// <returns>A node centred at x, placed for its spot among the column's options. Null if the templates are missing.</returns>
    public SkillTreeNodeUI PlaceOption(float x, int option, int optionCount)
    {
        if (nodeTemplate == null || nodeArea == null) return null;
        float y = Mathf.Round(centerY + (option - (optionCount - 1) * 0.5f) * optionSpacing);
        SkillTreeNodeUI node = GetNode();
        RectTransform rect = node.Rect;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -y);
        return node;
    }

    /// <summary>Joins the node to every option of the previous column. Lines light up where both ends are active.</summary>
    public void ConnectOption(SkillTreeNodeUI node, bool isActive)
    {
        if (node == null) return;
        Vector2 center = node.Rect.anchoredPosition;
        if (connectorTemplate != null && connectorArea != null)
        {
            for (int i = 0; i < previousPoints.Count; i++)
            {
                bool isLit = previousActive[i] && isActive;
                SkillTreeConnector connector = GetConnector();
                connector.SetPoints(previousPoints[i], new Vector2(center.x - nodeHalfWidth, center.y), isLit);
                // Lit lines are drawn last, so the chosen path sits on top where lines meet.
                if (isLit) connector.transform.SetAsLastSibling();
            }
        }
        currentPoints.Add(new Vector2(center.x + nodeHalfWidth, center.y));
        currentActive.Add(isActive);
    }

    /// <param name="unlockLevel">Shown as "Lv N" under the column; int.MaxValue shows nothing.</param>
    public void EndColumn(float x, int unlockLevel)
    {
        if (unlockLevel != int.MaxValue) PlaceLabel(x, $"Lv {unlockLevel}");
        if (currentPoints.Count == 0) return;

        previousPoints.Clear();
        previousPoints.AddRange(currentPoints);
        previousActive.Clear();
        previousActive.AddRange(currentActive);
        currentPoints.Clear();
        currentActive.Clear();
    }

    public void End()
    {
        HideFrom(nodes, usedNodes);
        HideFrom(connectors, usedConnectors);
        HideFrom(labels, usedLabels);
    }

    private void PlaceLabel(float x, string text)
    {
        if (levelLabelTemplate == null) return;
        while (labels.Count <= usedLabels)
        {
            TMP_Text created = Instantiate(levelLabelTemplate, nodeArea);
            created.name = $"Level Label {labels.Count}";
            labels.Add(created);
        }

        TMP_Text label = labels[usedLabels++];
        if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
        label.text = text;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -levelLabelY);
    }

    private SkillTreeNodeUI GetNode()
    {
        while (nodes.Count <= usedNodes)
        {
            SkillTreeNodeUI created = Instantiate(nodeTemplate, nodeArea);
            created.name = $"Node {nodes.Count}";
            created.Hovered += HandleHovered;
            created.Unhovered += HandleUnhovered;
            created.Clicked += HandleClicked;
            nodes.Add(created);
        }

        SkillTreeNodeUI node = nodes[usedNodes++];
        if (!node.gameObject.activeSelf) node.gameObject.SetActive(true);
        return node;
    }

    private SkillTreeConnector GetConnector()
    {
        while (connectors.Count <= usedConnectors)
        {
            SkillTreeConnector created = Instantiate(connectorTemplate, connectorArea);
            created.name = $"Line {connectors.Count}";
            connectors.Add(created);
        }

        SkillTreeConnector connector = connectors[usedConnectors++];
        if (!connector.gameObject.activeSelf) connector.gameObject.SetActive(true);
        return connector;
    }

    private void HideFrom<T>(List<T> items, int firstUnused) where T : Component
    {
        for (int i = firstUnused; i < items.Count; i++)
        {
            if (items[i].gameObject.activeSelf) items[i].gameObject.SetActive(false);
        }
    }

    private void HandleHovered(SkillTreeNodeUI node) => NodeHovered?.Invoke(node);
    private void HandleUnhovered(SkillTreeNodeUI node) => NodeUnhovered?.Invoke(node);
    private void HandleClicked(SkillTreeNodeUI node) => NodeClicked?.Invoke(node);
}
