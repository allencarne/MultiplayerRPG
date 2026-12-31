using UnityEngine;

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
/// </remarks>
public class DataTooltipSource : ThemedElement, ITooltipSource
{
    private enum Kind { None, Item, Skill, Text }

    [SerializeField] private TooltipPresenter presenter;
    [Tooltip("The local player's stats, for item requirements and skill damage.")]
    [SerializeField] private PlayerStats stats;
    [Tooltip("Stat icons and colours for item and skill text.")]
    [SerializeField] private RichTextTheme palette;

    private ItemTooltipBuilder itemBuilder;
    private SkillTooltipBuilder skillBuilder;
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
        skillBuilder = new SkillTooltipBuilder(palette);
        itemBuilder = new ItemTooltipBuilder(palette, new Color(0.9f, 0.3f, 0.3f));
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
        itemBuilder = new ItemTooltipBuilder(palette, theme.GetTextColor(UITextColorRole.Warning));
        Refresh();
    }

    public void ShowItem(InventorySlotData data)
    {
        if (data == null || data.item == null)
        {
            Hide();
            return;
        }
        kind = Kind.Item;
        item = data;
        Show();
    }

    public void ShowSkill(SkillData data)
    {
        if (data == null) return;
        kind = Kind.Skill;
        skill = data;
        Show();
    }

    public void ShowText(string textTitle, string textBody, Sprite textIcon)
    {
        kind = Kind.Text;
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
            case Kind.Item: itemBuilder.Fill(content, item, GetViewer()); return true;
            case Kind.Skill: skillBuilder.Fill(content, skill, GetViewer()); return true;
            case Kind.Text: FillText(content); return true;
            default: return false;
        }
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
