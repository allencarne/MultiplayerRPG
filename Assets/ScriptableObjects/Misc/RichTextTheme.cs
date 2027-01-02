using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Turns plain game text into rich text: stat names get their icon and colour, status effects their
/// icon, and quest words (enemies, places, items) their colour.
/// </summary>
/// <remarks>
/// The colours are the current UI theme's Keywords palette, so switching theme recolours tooltips and
/// quest text too. Cached lookups are dropped when the theme changes.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/RichTextTheme")]
public class RichTextTheme : ScriptableObject
{
    [Header("Colours")]
    [Tooltip("Colours come from the current UI theme's Keywords palette.")]
    [SerializeField] UIThemeSettings themeSettings;

    [Header("Icons")]
    [SerializeField] string statSpritePrefix;
    [SerializeField] string buffSpritePrefix;
    [SerializeField] string debuffSpritePrefix;
    [SerializeField] string ccSpritePrefix;
    [SerializeField] string coinSpriteName;

    [Header("Quest Keywords")]
    [SerializeField] ItemList itemList;
    [SerializeField] List<string> enemyKeywords;
    [SerializeField] List<string> locationKeywords;
    [SerializeField] List<string> objectiveKeywords;
    [SerializeField] List<string> nameKeywords;

    Dictionary<string, Func<string, string>> questStyles;
    Regex questRegex;

    Dictionary<string, Color> keywordColors;
    Regex keywordRegex;
    Regex statRegex;

    Dictionary<string, string> statusFormats;
    Regex statusRegex;

    // Used only when no theme settings are assigned (such as in EditMode tests).
    [NonSerialized] UIKeywordPalette fallbackColors;

    /// <summary>The current UI theme's keyword colours.</summary>
    public UIKeywordPalette Colors
    {
        get
        {
            UITheme theme = themeSettings != null ? themeSettings.CurrentTheme : null;
            if (theme != null) return theme.Keywords;
            return fallbackColors ??= new UIKeywordPalette();
        }
    }

    // Read by the tooltip builders.
    public Color Muted => Colors.Muted;
    public Color Recharge => Colors.GetStatColor(StatType.Recharge);
    public Color Mana => Colors.GetStatColor(StatType.Mana);
    public Color PhysicalDamage => Colors.PhysicalDamage;
    public Color TrueDamage => Colors.TrueDamage;
    public Color PercentHealthDamage => Colors.PercentHealthDamage;

    void OnEnable()
    {
        Invalidate();
        if (themeSettings != null) themeSettings.ThemeChanged += HandleThemeChanged;
    }

    void OnDisable()
    {
        if (themeSettings != null) themeSettings.ThemeChanged -= HandleThemeChanged;
    }

    void OnValidate() => Invalidate();
    void HandleThemeChanged(UITheme theme) => Invalidate();
    void Invalidate() { keywordColors = null; keywordRegex = null; statRegex = null; statusFormats = null; statusRegex = null; questStyles = null; questRegex = null; }

    public Color GetStatColor(StatType stat) => Colors.GetStatColor(stat);

    public string Format(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return ApplyStatusTokens(ApplyStatTokens(ApplyKeywords(text)));
    }

    public string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    public string Colorize(string text, Color color) => $"<color=#{Hex(color)}>{text}</color>";

    public string StatIcon(StatType stat) => $"<sprite name=\"{statSpritePrefix}{stat}\">";

    public string CoinIcon => $"<sprite name=\"{coinSpriteName}\">";

    public string Stat(StatType stat) => $"{StatIcon(stat)} {Colorize(stat.ToString(), GetStatColor(stat))}";

    public string FormatModifier(StatModifier mod)
    {
        bool percent = mod.modType == ModType.Percent;
        float v = percent ? mod.value * 100f : mod.value;
        string sign = v >= 0 ? "+" : "";
        string suffix = percent ? "%" : "";
        return $"{sign}{v:0.##}{suffix} {Stat(mod.statType)}";
    }

    string ApplyKeywords(string text)
    {
        if (keywordRegex == null) BuildKeywords();
        return keywordRegex.Replace(text, m => Colorize(m.Value, keywordColors[m.Value]));
    }

    public string ApplyStatTokens(string text)
    {
        statRegex ??= new Regex($@"\b({string.Join("|", Enum.GetNames(typeof(StatType)))})\b",RegexOptions.Compiled);
        return statRegex.Replace(text, m => Stat(Enum.Parse<StatType>(m.Value)));
    }

    public string ApplyPaletteTokens(string text)
    {
        if (keywordRegex == null) BuildKeywords();
        return keywordRegex.Replace(text, m => $"<color=#{Hex(keywordColors[m.Value])}>{m.Value}</color>");
    }

    void BuildKeywords()
    {
        UIKeywordPalette colors = Colors;
        Color health = colors.GetStatColor(StatType.Health);
        keywordColors = new()
        {
            ["Damage"] = colors.PhysicalDamage,
            ["Damaging"] = colors.PhysicalDamage,
            ["Heal"] = health,
            ["Healing"] = health,
            ["Buff"] = colors.Buff,
            ["Buffing"] = colors.Buff,
            ["Debuff"] = colors.Debuff,
            ["Debuffing"] = colors.Debuff,
            ["Dash"] = colors.Mobility,
            ["Leap"] = colors.Mobility,
            ["Jump"] = colors.Mobility,
            ["Flailing Edge"] = colors.Utility,
            ["Heavy Strike"] = colors.Utility,
            ["Mending Field"] = colors.Utility
        };

        keywordRegex = new Regex($@"\b({string.Join("|", keywordColors.Keys)})\b", RegexOptions.Compiled);
    }

    public string ApplyStatusTokens(string text)
    {
        if (statusRegex == null) BuildStatus();
        return statusRegex.Replace(text, m => statusFormats[m.Value]);
    }

    void BuildStatus()
    {
        statusFormats = new();
        UIKeywordPalette colors = Colors;

        foreach (BuffType b in Enum.GetValues(typeof(BuffType)))
            statusFormats[b.ToString()] = StatusText(buffSpritePrefix, b.ToString(), colors.Buff);

        foreach (DebuffType d in Enum.GetValues(typeof(DebuffType)))
            statusFormats[d.ToString()] = StatusText(debuffSpritePrefix, d.ToString(), colors.Debuff);

        foreach (ControlType c in Enum.GetValues(typeof(ControlType)))
            statusFormats[c.ToString()] = StatusText(ccSpritePrefix, c.ToString(), colors.CrowdControl);

        statusRegex = new Regex($@"\b({string.Join("|", statusFormats.Keys)})\b", RegexOptions.Compiled);
    }

    string StatusText(string prefix, string name, Color color) => $"<sprite name=\"{prefix}{name}\"> {Colorize(name, color)}";

    public string FormatQuest(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (questRegex == null) BuildQuestKeywords();

        return questRegex.Replace(text, m =>
            questStyles[m.Groups["word"].Value](m.Value));
    }

    void BuildQuestKeywords()
    {
        questStyles = new(StringComparer.OrdinalIgnoreCase);
        UIKeywordPalette colors = Colors;

        // Items first, so any list below wins if a name appears in both
        if (itemList != null)
            AddQuestWords(itemList.allItems.Where(i => i != null).Select(i => i.ITEM_NAME),
                          t => Colorize(t, colors.QuestItem));

        AddQuestWords(enemyKeywords, t => Colorize(t, colors.Enemy));
        AddQuestWords(locationKeywords, t => Colorize(t, colors.Location));
        AddQuestWords(objectiveKeywords, t => Colorize(t, colors.Objective));
        AddQuestWords(nameKeywords, t => $"<b>{t}</b>");

        if (questStyles.Count == 0) { questRegex = new Regex("(?!)"); return; } // matches nothing

        // Longest first, so "Giant Coconut" and "Coconut Sprouts" beat "Coconut"
        var keys = questStyles.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape);
        questRegex = new Regex($@"\b(?<word>{string.Join("|", keys)})s?\b",
                               RegexOptions.Compiled | RegexOptions.IgnoreCase);
    }

    void AddQuestWords(IEnumerable<string> words, Func<string, string> style)
    {
        if (words == null) return;
        foreach (string w in words)
            if (!string.IsNullOrWhiteSpace(w)) questStyles[w.Trim()] = style;
    }
}

public enum BuffType
{
    Might,
    Haste,
    Alacrity,
    Protection,
    Agility,
    Phase,
    Immovable,
    Immunity,
    Regeneration,
    Replenishment,
    Resurgence
}

public enum DebuffType
{
    Weakness,
    Slow,
    Impede,
    Vulnerability,
    Exhaust,
    Bleed
}

public enum ControlType
{
    Immobilize,
    Silence,
    Disarm,
    KnockBack,
    KnockUp,
    Stun,
    Pull,
    Incapacitate
}
