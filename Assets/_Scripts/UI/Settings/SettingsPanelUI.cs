using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The settings window: a tab per SettingsCategory, and a page of rows built from the open category's
/// settings (a section title, then a slider, toggle, choice or key binding row per setting). Hovering a
/// row shows what it does. Values go through SettingsStore; this window only shows and changes them.
/// </summary>
public class SettingsPanelUI : ThemedElement
{
    [SerializeField] private SettingsStore store;
    [Tooltip("One tab each, in this order.")]
    [SerializeField] private SettingsCategory[] categories = new SettingsCategory[0];

    [Header("Tabs")]
    [Tooltip("The first tab. More are copied from it.")]
    [SerializeField] private SettingsTabUI tabTemplate;

    [Header("Page")]
    [SerializeField] private ScrollRect pageScroll;
    [Tooltip("Row templates, kept hidden in the page and copied as needed.")]
    [SerializeField] private TMP_Text sectionTemplate;
    [SerializeField] private SettingSliderRowUI sliderTemplate;
    [SerializeField] private SettingToggleRowUI toggleTemplate;
    [SerializeField] private SettingChoiceRowUI choiceTemplate;
    [SerializeField] private SettingKeyBindingRowUI keyBindingTemplate;
    [SerializeField] private SettingActionRowUI actionTemplate;

    [Header("Footer")]
    [SerializeField] private TMP_Text descriptionText;
    [Tooltip("Puts every setting on the open tab back to its default.")]
    [SerializeField] private Button restoreButton;
    [SerializeField] private string idleDescription = "Hover a setting to read what it does.";

    private readonly SettingsRules rules = new SettingsRules();
    private readonly List<SettingsTabUI> tabs = new List<SettingsTabUI>();
    private SettingsPool<TMP_Text> sectionPool;
    private SettingsPool<SettingSliderRowUI> sliderPool;
    private SettingsPool<SettingToggleRowUI> togglePool;
    private SettingsPool<SettingChoiceRowUI> choicePool;
    private SettingsPool<SettingKeyBindingRowUI> keyBindingPool;
    private SettingsPool<SettingActionRowUI> actionPool;
    private int openIndex;

    private Color openTabColor = new Color(1f, 0.93f, 0.74f);
    private Color closedTabColor = new Color(0.86f, 0.8f, 0.7f);
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);

    /// <summary>The first tab, for a controller's first selection.</summary>
    public GameObject FirstSelectable => tabTemplate != null ? tabTemplate.SelectableObject : null;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (store == null) Debug.LogError($"{name}: SettingsPanelUI has no SettingsStore.", this);
        if (restoreButton != null) restoreButton.onClick.AddListener(RestoreDefaults);
        BuildTabs();
        OpenCategory(openIndex);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (restoreButton != null) restoreButton.onClick.RemoveListener(RestoreDefaults);
        if (store != null) store.Save();
    }

    protected override void ApplyTheme(UITheme theme)
    {
        openTabColor = theme.GetTextColor(UITextColorRole.Accent);
        closedTabColor = theme.GetTextColor(UITextColorRole.Secondary);
        quietColor = theme.GetTextColor(UITextColorRole.Secondary);
        accentColor = theme.GetTextColor(UITextColorRole.Accent);
        ShowTabStates();
    }

    public void OpenCategory(int index)
    {
        if (categories.Length == 0)
        {
            Debug.LogWarning($"{name}: SettingsPanelUI has no categories to show.", this);
            return;
        }
        openIndex = Mathf.Clamp(index, 0, categories.Length - 1);
        ShowTabStates();
        BuildPage(categories[openIndex]);
        ShowDescription(idleDescription, quietColor);
        if (pageScroll != null) pageScroll.verticalNormalizedPosition = 1f;
    }

    public void RestoreDefaults()
    {
        if (store == null || categories.Length == 0) return;
        SettingsCategory category = categories[openIndex];
        foreach (SettingsSection section in category.Sections)
        {
            foreach (SettingDefinition setting in section.Settings)
            {
                if (setting != null && setting.Kind != SettingKind.KeyBinding && setting.Kind != SettingKind.Action) store.ResetToDefault(setting);
            }
        }
        RefreshRows();
        ShowDescription($"Restored the defaults for {category.DisplayName}.", accentColor);
    }

    private void BuildTabs()
    {
        if (tabs.Count > 0 || tabTemplate == null) return;
        for (int i = 0; i < categories.Length; i++)
        {
            SettingsTabUI tab = i == 0 ? tabTemplate : Instantiate(tabTemplate, tabTemplate.transform.parent);
            tab.Index = i;
            tab.Show(categories[i]);
            tab.Clicked += HandleTabClicked;
            tabs.Add(tab);
        }
    }

    private void ShowTabStates()
    {
        for (int i = 0; i < tabs.Count; i++) tabs[i].SetOpen(i == openIndex, openTabColor, closedTabColor);
    }

    private void BuildPage(SettingsCategory category)
    {
        EnsurePools();
        ReleaseRows();
        foreach (SettingsSection section in category.Sections)
        {
            if (!string.IsNullOrEmpty(section.Title))
            {
                TMP_Text header = sectionPool.Get();
                if (header != null) header.text = section.Title;
            }
            foreach (SettingDefinition setting in section.Settings)
            {
                if (setting == null) continue;
                SettingRowUI row = GetRow(setting.Kind);
                if (row == null)
                {
                    Debug.LogWarning($"{name}: no row template for {setting.Kind} settings, so '{setting.Label}' isn't shown.", this);
                    continue;
                }
                row.Hovered -= HandleRowHovered;
                row.Hovered += HandleRowHovered;
                row.Bind(setting, store, rules);
            }
        }
    }

    private void EnsurePools()
    {
        if (sectionPool != null) return;
        sectionPool = new SettingsPool<TMP_Text>(sectionTemplate);
        sliderPool = new SettingsPool<SettingSliderRowUI>(sliderTemplate);
        togglePool = new SettingsPool<SettingToggleRowUI>(toggleTemplate);
        choicePool = new SettingsPool<SettingChoiceRowUI>(choiceTemplate);
        keyBindingPool = new SettingsPool<SettingKeyBindingRowUI>(keyBindingTemplate);
        actionPool = new SettingsPool<SettingActionRowUI>(actionTemplate);
    }

    private SettingRowUI GetRow(SettingKind kind) => kind switch
    {
        SettingKind.Slider => sliderPool.Get(),
        SettingKind.Toggle => togglePool.Get(),
        SettingKind.Choice => choicePool.Get(),
        SettingKind.Action => actionPool.Get(),
        _ => keyBindingPool.Get(),
    };

    private void ReleaseRows()
    {
        sectionPool.ReleaseAll();
        sliderPool.ReleaseAll();
        togglePool.ReleaseAll();
        choicePool.ReleaseAll();
        keyBindingPool.ReleaseAll();
        actionPool.ReleaseAll();
    }

    private void RefreshRows()
    {
        foreach (SettingSliderRowUI row in sliderPool.Used()) row.ShowValue();
        foreach (SettingToggleRowUI row in togglePool.Used()) row.ShowValue();
        foreach (SettingChoiceRowUI row in choicePool.Used()) row.ShowValue();
    }

    private void HandleTabClicked(SettingsTabUI tab)
    {
        if (tab.Index != openIndex) OpenCategory(tab.Index);
    }

    private void HandleRowHovered(SettingRowUI row)
    {
        SettingDefinition setting = row.Definition;
        if (setting == null) return;
        string text = string.IsNullOrEmpty(setting.Description) ? setting.Label : setting.Description;
        ShowDescription(text, quietColor);
    }

    private void ShowDescription(string text, Color color)
    {
        if (descriptionText == null) return;
        descriptionText.text = text;
        descriptionText.color = color;
    }
}
