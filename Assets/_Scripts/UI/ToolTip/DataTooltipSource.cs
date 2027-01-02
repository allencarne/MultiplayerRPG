using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// The tooltip source for code that hands over data directly: an item, a skill, or a title and text.
/// Player's ShowToolTip, ShowSkillToolTip and ShowTextToolTip forward here, so the inventory, skill
/// bar, skill tree, quest rewards, vendor and upgrade window all use the new tooltip.
/// </summary>
/// <remarks>
/// One per player UI, beside the TooltipPresenter. Every caller shares it, as they shared the old
/// tooltip, so a hide from any of them hides what it shows.
/// These calls don't say which object they're about, so their tooltips follow the mouse. Sources moved
/// to TooltipTrigger also get placed beside the selected object for controllers.
/// Refreshes on a level-up, so an item's red requirement clears while its tooltip is open.
/// Action hints name the controller's Submit and Cancel buttons from the EventSystem's UI module, the
/// same buttons that press them, so the hints can't name a button that does nothing.
/// </remarks>
public class DataTooltipSource : ThemedElement, ITooltipSource
{
    private enum Kind { None, Item, Skill, Text }

    // Must match the control scheme's name in PlayerControls.inputactions and the UI actions' group.
    private const string GamepadScheme = "Gamepad";

    [SerializeField] private TooltipPresenter presenter;
    [Tooltip("The local player's stats, for item requirements and skill damage.")]
    [SerializeField] private PlayerStats stats;
    [Tooltip("Stat icons and colours for item and skill text.")]
    [SerializeField] private RichTextTheme palette;
    [Tooltip("Optional: the player's input, to name controller buttons in hints. Empty finds it on the player.")]
    [SerializeField] private PlayerInput playerInput;

    private readonly TooltipControlNames controlNames = new TooltipControlNames();
    private ItemTooltipBuilder itemBuilder;
    private SkillTooltipBuilder skillBuilder;
    private TooltipActionSet actions;
    private Kind kind;
    private InventorySlotData item;
    private SkillData skill;
    private string title;
    private string body;
    private Sprite icon;

    private void Awake()
    {
        if (presenter == null) Debug.LogError($"{name}: DataTooltipSource has no TooltipPresenter.", this);
        if (stats == null) Debug.LogWarning($"{name}: DataTooltipSource has no PlayerStats, so item requirements always show as met.", this);
        if (playerInput == null) playerInput = GetComponentInParent<PlayerInput>();
        if (playerInput == null) Debug.LogWarning($"{name}: DataTooltipSource found no PlayerInput, so hints always name mouse buttons.", this);
        skillBuilder = new SkillTooltipBuilder(palette);
        // Replaced by ApplyTheme as soon as the theme is known; this only covers a missing theme.
        itemBuilder = new ItemTooltipBuilder(palette, null, Color.red);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (stats != null) stats.PlayerLevel.OnValueChanged += HandleLevelChanged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (stats != null) stats.PlayerLevel.OnValueChanged -= HandleLevelChanged;
    }

    protected override void ApplyTheme(UITheme theme)
    {
        itemBuilder = new ItemTooltipBuilder(palette, theme.Items, theme.GetTextColor(UITextColorRole.Warning));
        Refresh();
    }

    /// <param name="hints">What clicking this item does here, such as Equip in the bags or Buy at a shop.</param>
    public void ShowItem(InventorySlotData data, TooltipActionSet hints = default)
    {
        if (data == null || data.item == null)
        {
            Hide();
            return;
        }
        kind = Kind.Item;
        item = data;
        actions = hints;
        Show();
    }

    /// <param name="hints">What clicking this skill does here, such as Choose in the skill tree.</param>
    public void ShowSkill(SkillData data, TooltipActionSet hints = default)
    {
        if (data == null) return;
        kind = Kind.Skill;
        skill = data;
        actions = hints;
        Show();
    }

    public void ShowText(string textTitle, string textBody, Sprite textIcon)
    {
        kind = Kind.Text;
        actions = default;
        title = textTitle;
        body = textBody;
        icon = textIcon;
        Show();
    }

    public void Hide()
    {
        if (presenter != null) presenter.Hide(this);
    }

    public bool FillTooltip(TooltipContent content)
    {
        switch (kind)
        {
            case Kind.Item: itemBuilder.Fill(content, item, GetViewer()); break;
            case Kind.Skill: skillBuilder.Fill(content, skill, GetViewer()); break;
            case Kind.Text: FillText(content); break;
            default: return false;
        }
        AddHints(content);
        return true;
    }

    // Named on every fill, so a refresh after switching to a controller shows its buttons.
    private void AddHints(TooltipContent content)
    {
        bool isGamepad = playerInput != null && playerInput.currentControlScheme == GamepadScheme;
        InputSystemUIInputModule uiModule = isGamepad && EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
        string submitName = uiModule != null ? GetGamepadName(uiModule.submit) : null;
        string cancelName = uiModule != null ? GetGamepadName(uiModule.cancel) : null;
        for (int i = 0; i < TooltipActionSet.MaxCount; i++)
        {
            TooltipAction action = actions.Get(i);
            if (action.IsEmpty) continue;
            string control = controlNames.GetName(action.Control, isGamepad, submitName, cancelName);
            if (control != null) content.AddHint(control, action.Action);
        }
    }

    private string GetGamepadName(InputActionReference reference)
    {
        if (reference == null || reference.action == null) return null;
        return reference.action.GetBindingDisplayString(InputBinding.MaskByGroup(GamepadScheme));
    }

    private void FillText(TooltipContent content)
    {
        content.Title = title;
        content.Icon = icon;
        if (string.IsNullOrEmpty(body)) return;
        content.Body = palette != null ? palette.Format(body.Trim()) : body.Trim();
    }

    // Display only, from values the server already synced to this client.
    private TooltipViewer GetViewer()
    {
        if (stats == null) return default;
        return new TooltipViewer(stats.PlayerLevel.Value, stats.playerClass.ToString(), stats.TotalDamage);
    }

    private void Show()
    {
        if (presenter != null) presenter.Show(this, null, TooltipAnchor.Pointer);
    }

    private void Refresh()
    {
        if (presenter != null) presenter.Refresh(this);
    }

    private void HandleLevelChanged(int previous, int current) => Refresh();
}
