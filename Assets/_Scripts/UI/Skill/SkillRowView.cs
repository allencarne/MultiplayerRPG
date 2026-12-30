using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The Skill panel's top row: one column per skill bar slot, with the slot's options stacked
/// under its name. A slot the class doesn't fill shows one empty, locked node.
/// </summary>
public class SkillRowView : MonoBehaviour
{
    [Tooltip("Inactive node copied for each option.")]
    [SerializeField] private SkillTreeNodeUI nodeTemplate;
    [SerializeField] private RectTransform nodeArea;
    [Tooltip("One label per skill slot, in SkillType order: Basic, Offensive, Mobility, Defensive, Utility, Ultimate.")]
    [SerializeField] private TMP_Text[] slotLabels = new TMP_Text[0];
    [SerializeField] private string[] slotNames = { "Basic", "Offense", "Mobility", "Defense", "Utility", "Ultimate" };

    [Header("Layout (UI pixels from the node area's top-left)")]
    [SerializeField] private float firstColumnX = 58f;
    [SerializeField] private float columnSpacing = 36f;
    [SerializeField] private float firstRowY = 16f;
    [SerializeField] private float rowSpacing = 18f;

    private readonly List<SkillTreeNodeUI> nodes = new List<SkillTreeNodeUI>();

    public event Action<SkillTreeNodeUI> NodeHovered;
    public event Action<SkillTreeNodeUI> NodeUnhovered;
    public event Action<SkillTreeNodeUI> NodeClicked;

    private void Awake()
    {
        if (nodeTemplate == null || nodeArea == null) Debug.LogError($"{name}: SkillRowView is missing its node template or node area.", this);
    }

    public string GetSlotName(int slot) => slot >= 0 && slot < slotNames.Length ? slotNames[slot] : ((ActiveSkillData.SkillType)slot).ToString();

    public void Show(ClassDefinition shown, SkillLoadout loadout, int level, int seenLevel, bool isOwnClass, SkillTreeNodeStates states)
    {
        if (nodeTemplate == null || nodeArea == null) return;
        SkillTreeLayout layout = shown.Layout;
        int used = 0;

        for (int slot = 0; slot < layout.SkillSlotCount; slot++)
        {
            if (slot < slotLabels.Length && slotLabels[slot] != null) slotLabels[slot].text = GetSlotName(slot);
            SkillOption[] options = shown.GetSkillOptions((ActiveSkillData.SkillType)slot);

            if (options.Length == 0)
            {
                SkillTreeNodeUI empty = PlaceNode(used++, slot, 0);
                empty.SetContent(SkillTreeNodeUI.NodeKind.Skill, slot, SkillLoadout.None, null, int.MaxValue, false, null);
                empty.SetState(SkillNodeState.Locked, false);
                continue;
            }

            for (int option = 0; option < options.Length; option++)
            {
                SkillTreeNodeUI node = PlaceNode(used++, slot, option);
                SkillOption skillOption = options[option];
                node.SetContent(SkillTreeNodeUI.NodeKind.Skill, slot, option, skillOption?.Skill, skillOption != null ? skillOption.UnlockLevel : int.MaxValue, false, null);
                SkillNodeState state = states.GetSkillState(layout, loadout, slot, option, level, seenLevel, isOwnClass);
                node.SetState(state, states.IsGlowing(state));
            }
        }

        for (int i = used; i < nodes.Count; i++)
        {
            if (nodes[i].gameObject.activeSelf) nodes[i].gameObject.SetActive(false);
        }
    }

    private SkillTreeNodeUI PlaceNode(int index, int column, int row)
    {
        SkillTreeNodeUI node = GetNode(index);
        RectTransform rect = node.Rect;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(firstColumnX + column * columnSpacing, -(firstRowY + row * rowSpacing));
        return node;
    }

    private SkillTreeNodeUI GetNode(int index)
    {
        while (nodes.Count <= index)
        {
            SkillTreeNodeUI node = Instantiate(nodeTemplate, nodeArea);
            node.name = $"Skill Node {nodes.Count}";
            node.Hovered += HandleHovered;
            node.Unhovered += HandleUnhovered;
            node.Clicked += HandleClicked;
            nodes.Add(node);
        }

        SkillTreeNodeUI result = nodes[index];
        if (!result.gameObject.activeSelf) result.gameObject.SetActive(true);
        return result;
    }

    private void HandleHovered(SkillTreeNodeUI node) => NodeHovered?.Invoke(node);
    private void HandleUnhovered(SkillTreeNodeUI node) => NodeUnhovered?.Invoke(node);
    private void HandleClicked(SkillTreeNodeUI node) => NodeClicked?.Invoke(node);
}
