using System;
using TMPro;
using UnityEngine;

/// <summary>
/// The Skill panel's talent line: the class emblem on the left, then each talent node in a column
/// (single talents as one hexagon, choices as stacked squares), joined by lines. Lines along the
/// player's picks light up.
/// </summary>
public class TalentLineView : MonoBehaviour
{
    [SerializeField] private SkillTreeNodeUI emblem;
    [SerializeField] private SkillTreeColumnLine line;
    [Tooltip("Shown after the last node when the class leads to another, e.g. 'Choose a class at level 10'.")]
    [SerializeField] private TMP_Text endCapText;
    [SerializeField] private Sprite singleFrame;
    [Tooltip("Square frame for talent choices and the class emblem.")]
    [SerializeField] private Sprite choiceFrame;

    [Header("Layout (UI pixels from the area's top-left)")]
    [SerializeField] private float emblemX = 18f;
    [SerializeField] private float emblemHalfWidth = 16f;
    [SerializeField] private float firstColumnX = 58f;
    [SerializeField] private float lastColumnX = 238f;
    [SerializeField] private float maxColumnSpacing = 36f;

    public event Action<SkillTreeNodeUI> NodeHovered;
    public event Action<SkillTreeNodeUI> NodeUnhovered;
    public event Action<SkillTreeNodeUI> NodeClicked;

    public SkillTreeNodeUI Emblem => emblem;

    private void Awake()
    {
        if (emblem == null || line == null)
        {
            Debug.LogError($"{name}: TalentLineView is missing its emblem or SkillTreeColumnLine.", this);
            return;
        }
        emblem.Hovered += node => NodeHovered?.Invoke(node);
        emblem.Unhovered += node => NodeUnhovered?.Invoke(node);
        emblem.Clicked += node => NodeClicked?.Invoke(node);
        line.NodeHovered += node => NodeHovered?.Invoke(node);
        line.NodeUnhovered += node => NodeUnhovered?.Invoke(node);
        line.NodeClicked += node => NodeClicked?.Invoke(node);
    }

    public void Show(SkillTreeViewData view)
    {
        if (emblem == null || line == null) return;
        line.Begin();
        ShowEmblem(view);
        line.StartFrom(new Vector2(emblemX + emblemHalfWidth, -line.CenterY), view.IsOwnClass);

        TalentNodeDefinition[] talents = view.Shown.Talents;
        float spacing = talents.Length > 1 ? Mathf.Min(maxColumnSpacing, (lastColumnX - firstColumnX) / (talents.Length - 1)) : 0f;
        float lastX = emblemX;
        for (int node = 0; node < talents.Length; node++)
        {
            lastX = Mathf.Round(firstColumnX + node * spacing);
            ShowColumn(view, node, lastX);
        }

        ShowEndCap(view.Shown, lastX);
        line.End();
    }

    private void ShowEmblem(SkillTreeViewData view)
    {
        emblem.SetContent(SkillTreeNodeUI.NodeKind.Emblem, SkillLoadout.None, 0, null, view.Shown.MinLevel, false, choiceFrame, false);
        emblem.SetIcon(view.Shown.Icon);
        emblem.SetState(view.IsOwnClass ? SkillNodeState.Equipped : SkillNodeState.Preview, false);
    }

    private void ShowColumn(SkillTreeViewData view, int node, float x)
    {
        TalentNodeDefinition talent = view.Shown.Talents[node];
        TalentOption[] options = talent != null ? talent.Options : Array.Empty<TalentOption>();
        if (options.Length == 0) return;

        bool isSingle = options.Length == 1;
        int columnLevel = view.Shown.Layout.GetFirstTalentUnlockLevel(node);
        for (int option = 0; option < options.Length; option++)
        {
            SkillTreeNodeUI ui = line.PlaceOption(x, option, options.Length);
            if (ui == null) return;
            TalentOption talentOption = options[option];
            int unlockLevel = talentOption != null ? talentOption.UnlockLevel : int.MaxValue;
            ui.SetContent(SkillTreeNodeUI.NodeKind.Talent, node, option, talentOption?.Passive, unlockLevel, isSingle,
                isSingle ? singleFrame : choiceFrame, unlockLevel != columnLevel);

            SkillNodeState state = view.GetTalentState(node, option);
            ui.SetState(state, view.IsGlowing(state));
            line.ConnectOption(ui, state == SkillNodeState.Equipped);
        }
        line.EndColumn(x, columnLevel);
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
        rect.anchoredPosition = new Vector2(lastX + line.NodeHalfWidth + 8f, -line.CenterY);
    }
}
