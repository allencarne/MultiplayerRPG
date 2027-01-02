using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One icon in the Skill panel: a skill option, a talent option, or the class emblem. Shows its
/// state (locked with its level, glowing when there's something to pick, gold when equipped) and
/// tells the panel when it's hovered, selected or clicked.
/// </summary>
public class SkillTreeNodeUI : ThemedElement, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public enum NodeKind { Skill, Talent, Emblem }

    [SerializeField] private Button button;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [Tooltip("Pulses behind the frame while the node glows. Its UIPulse runs while it's active. Takes the frame's shape.")]
    [SerializeField] private Image glow;
    [Tooltip("Shows the unlock level on locked and preview nodes.")]
    [SerializeField] private TMP_Text levelText;
    [Tooltip("UISelectionFeedback's outline. Optional; takes the node's shape when it has one.")]
    [SerializeField] private Image selectionFrame;

    private Color equippedColor = new Color(1f, 0.93f, 0.74f);
    private Color normalColor = Color.white;
    private Color quietColor = new Color(0.6f, 0.6f, 0.6f);
    private Color lockedColor = new Color(0.35f, 0.35f, 0.35f);
    // Used only until the theme is known.
    private readonly UISkillPalette fallbackSkillColors = new UISkillPalette();
    private bool showsOwnLevel;
    // The sprites the node was built with, put back when a shape is cleared. Captured on first use.
    private SkillNodeShape builtShape;

    public event Action<SkillTreeNodeUI> Hovered;
    public event Action<SkillTreeNodeUI> Unhovered;
    public event Action<SkillTreeNodeUI> Clicked;

    public NodeKind Kind { get; private set; }
    /// <summary>The skill slot (as an int) or talent node this option belongs to.</summary>
    public int Group { get; private set; }
    /// <summary>The option's index in its slot or node. None (-1) for an empty slot.</summary>
    public int Option { get; private set; }
    public SkillData Data { get; private set; }
    public int UnlockLevel { get; private set; }
    public SkillNodeState State { get; private set; } = SkillNodeState.Locked;
    public bool IsSingleTalent { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    // Not set in Awake: the panel can fill in the emblem before the emblem's own Awake has run.
    private bool IsReady => button != null && frame != null && icon != null;

    private void Awake()
    {
        if (!IsReady)
        {
            Debug.LogError($"{name}: SkillTreeNodeUI is missing its button, frame or icon.", this);
            return;
        }
        button.onClick.AddListener(HandleClick);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Unhovered?.Invoke(this);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        equippedColor = theme.GetTextColor(UITextColorRole.Accent);
        normalColor = theme.GetTextColor(UITextColorRole.Primary);
        quietColor = theme.GetTextColor(UITextColorRole.Secondary);
        lockedColor = theme.GetTextColor(UITextColorRole.Disabled);
        ApplyState();
    }

    /// <param name="shape">The node's border sprites; null keeps the ones it was built with.</param>
    /// <param name="showsOwnLevel">
    /// Write the unlock level on the node while it's locked. Only needed when it differs from the
    /// level written under its column.
    /// </param>
    public void SetContent(NodeKind kind, int group, int option, SkillData data, int unlockLevel, bool isSingleTalent, SkillNodeShape shape, bool showsOwnLevel)
    {
        Kind = kind;
        Group = group;
        Option = option;
        Data = data;
        UnlockLevel = unlockLevel;
        IsSingleTalent = isSingleTalent;
        this.showsOwnLevel = showsOwnLevel;
        if (!IsReady) return;

        ApplyShape(shape);
        icon.sprite = data != null ? data.Icon : null;
        icon.enabled = icon.sprite != null;
    }

    private void ApplyShape(SkillNodeShape shape)
    {
        if (builtShape == null) builtShape = new SkillNodeShape(frame.sprite, glow != null ? glow.sprite : null, selectionFrame != null ? selectionFrame.sprite : null);
        SkillNodeShape target = shape ?? builtShape;
        SetSprite(frame, target.Frame != null ? target.Frame : builtShape.Frame);
        SetSprite(glow, target.Glow != null ? target.Glow : builtShape.Glow);
        SetSprite(selectionFrame, target.Outline != null ? target.Outline : builtShape.Outline);
    }

    // 9-sliced sprites (the square kit frames) stretch by their border; whole-shape sprites like the diamond don't.
    private void SetSprite(Image image, Sprite sprite)
    {
        if (image == null || image.sprite == sprite) return;
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
    }

    /// <summary>For the class emblem, which shows a class icon instead of a skill.</summary>
    public void SetIcon(Sprite sprite)
    {
        if (!IsReady) return;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    public void SetState(SkillNodeState state, bool isGlowing)
    {
        State = state;
        if (glow != null && glow.gameObject.activeSelf != isGlowing) glow.gameObject.SetActive(isGlowing);
        ApplyState();
    }

    public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke(this);
    public void OnPointerExit(PointerEventData eventData) => Unhovered?.Invoke(this);
    public void OnSelect(BaseEventData eventData) => Hovered?.Invoke(this);
    public void OnDeselect(BaseEventData eventData) => Unhovered?.Invoke(this);

    private void HandleClick() => Clicked?.Invoke(this);

    private void ApplyState()
    {
        if (!IsReady) return;
        frame.color = GetFrameColor();
        icon.color = GetIconColor();

        if (levelText == null) return;
        bool showsLevel = showsOwnLevel && (State == SkillNodeState.Locked || State == SkillNodeState.Preview)
            && Option >= 0 && UnlockLevel != int.MaxValue;
        if (levelText.gameObject.activeSelf != showsLevel) levelText.gameObject.SetActive(showsLevel);
        if (showsLevel) levelText.text = UnlockLevel.ToString();
    }

    private Color GetFrameColor() => State switch
    {
        SkillNodeState.Equipped => equippedColor,
        SkillNodeState.Available => normalColor,
        SkillNodeState.New => normalColor,
        SkillNodeState.Unequipped => quietColor,
        SkillNodeState.Preview => quietColor,
        _ => lockedColor,
    };

    // Locked icons sit behind their level number, so they're darkened most.
    private Color GetIconColor()
    {
        UISkillPalette colors = Theme != null ? Theme.Skills : fallbackSkillColors;
        return State switch
        {
            SkillNodeState.Locked => colors.TreeLockedIcon,
            SkillNodeState.Unequipped => colors.TreeUnequippedIcon,
            SkillNodeState.Preview => colors.TreePreviewIcon,
            _ => colors.TreeEquippedIcon,
        };
    }
}
