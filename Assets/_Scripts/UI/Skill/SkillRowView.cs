using System;
using TMPro;
using UnityEngine;

/// <summary>
/// The Skill panel's top row: one column per skill bar slot, the slot's options centred and joined
/// to the next slot by lines, like the talent line. A slot the class doesn't fill shows one empty,
/// locked node so the line stays unbroken.
/// </summary>
public class SkillRowView : MonoBehaviour
{
    [SerializeField] private SkillTreeColumnLine line;
    [Tooltip("One label per skill slot, in SkillType order: Basic, Offensive, Mobility, Defensive, Utility, Ultimate.")]
    [SerializeField] private TMP_Text[] slotLabels = new TMP_Text[0];
    [SerializeField] private string[] slotNames = { "Basic", "Offense", "Mobility", "Defense", "Utility", "Ultimate" };

    [Header("Layout (UI pixels from the row's top-left)")]
    [SerializeField] private float firstColumnX = 58f;
    [SerializeField] private float columnSpacing = 36f;

    public event Action<SkillTreeNodeUI> NodeHovered;
    public event Action<SkillTreeNodeUI> NodeUnhovered;
    public event Action<SkillTreeNodeUI> NodeClicked;

    private void Awake()
    {
        if (line == null)
        {
            Debug.LogError($"{name}: SkillRowView has no SkillTreeColumnLine.", this);
            return;
        }
        line.NodeHovered += node => NodeHovered?.Invoke(node);
        line.NodeUnhovered += node => NodeUnhovered?.Invoke(node);
        line.NodeClicked += node => NodeClicked?.Invoke(node);
    }

    public string GetSlotName(int slot) => slot >= 0 && slot < slotNames.Length ? slotNames[slot] : ((ActiveSkillData.SkillType)slot).ToString();

    public void Show(SkillTreeViewData view)
    {
        if (line == null) return;
        line.Begin();
        SkillTreeLayout layout = view.Shown.Layout;
        for (int slot = 0; slot < layout.SkillSlotCount; slot++)
        {
            if (slot < slotLabels.Length && slotLabels[slot] != null) slotLabels[slot].text = GetSlotName(slot);
            ShowSlot(view, slot, Mathf.Round(firstColumnX + slot * columnSpacing));
        }
        line.End();
    }

    private void ShowSlot(SkillTreeViewData view, int slot, float x)
    {
        SkillOption[] options = view.Shown.GetSkillOptions((ActiveSkillData.SkillType)slot);
        if (options.Length == 0)
        {
            ShowEmptySlot(slot, x);
            return;
        }

        int columnLevel = view.Shown.Layout.GetFirstSkillUnlockLevel(slot);
        for (int option = 0; option < options.Length; option++)
        {
            SkillTreeNodeUI node = line.PlaceOption(x, option, options.Length);
            if (node == null) return;
            SkillOption skillOption = options[option];
            int unlockLevel = skillOption != null ? skillOption.UnlockLevel : int.MaxValue;
            node.SetContent(SkillTreeNodeUI.NodeKind.Skill, slot, option, skillOption?.Skill, unlockLevel, false, null, unlockLevel != columnLevel);

            SkillNodeState state = view.GetSkillState(slot, option);
            node.SetState(state, view.IsGlowing(state));
            line.ConnectOption(node, state == SkillNodeState.Equipped);
        }
        line.EndColumn(x, columnLevel);
    }

    private void ShowEmptySlot(int slot, float x)
    {
        SkillTreeNodeUI empty = line.PlaceOption(x, 0, 1);
        if (empty == null) return;
        empty.SetContent(SkillTreeNodeUI.NodeKind.Skill, slot, SkillLoadout.None, null, int.MaxValue, false, null, false);
        empty.SetState(SkillNodeState.Locked, false);
        line.ConnectOption(empty, false);
        line.EndColumn(x, int.MaxValue);
    }
}
