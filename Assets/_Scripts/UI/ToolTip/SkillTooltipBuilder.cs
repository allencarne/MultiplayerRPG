using System.Text;
using UnityEngine;

/// <summary>
/// Fills a tooltip for a skill or talent: its name and icon, its description, its damage worked out
/// for the player, and its cooldown, mana cost and cast time.
/// </summary>
public class SkillTooltipBuilder
{
    private readonly RichTextTheme palette;
    private readonly StringBuilder text = new StringBuilder();
    private readonly StringBuilder breakdown = new StringBuilder();

    public SkillTooltipBuilder(RichTextTheme palette)
    {
        this.palette = palette;
        if (palette == null) Debug.LogWarning("SkillTooltipBuilder: no RichTextTheme, so skill tooltips can't colour their text.");
    }

    /// <summary>Clears the content and fills it with this skill. Add action hints afterwards.</summary>
    public void Fill(TooltipContent content, SkillData skill, TooltipViewer viewer)
    {
        content.Clear();
        if (skill == null || palette == null) return;

        content.Title = string.IsNullOrEmpty(skill.Name) ? skill.name : skill.Name;
        content.Icon = skill.Icon;

        text.Clear();
        if (!string.IsNullOrEmpty(skill.Description))
        {
            text.AppendLine(palette.Format(skill.Description.Trim()));
            text.AppendLine();
        }

        DamageEffect damage = skill.FindDamageEffect();
        if (damage != null) text.AppendLine(FormatDamageLine(damage, viewer));
        AppendCosts(skill);
        content.Body = text.ToString().TrimEnd();
    }

    /// <summary>"130 Damage (50 + 100% Power + 2 per level)": the total for this player, then where it comes from.</summary>
    public string FormatDamageLine(DamageEffect damage, TooltipViewer viewer)
    {
        bool isPercent = damage.DamageType != DamageType.Flat && damage.DamageType != DamageType.True;
        string suffix = isPercent ? "%" : "";

        StringBuilder line = new StringBuilder();
        if (viewer.HasStats)
        {
            float total = damage.BaseDamage + (viewer.TotalDamage * damage.DamageRatio) + (viewer.Level * damage.PerLevelBonus);
            line.Append($"<b>{total:0.#}{suffix}</b> ");
        }

        line.Append(palette.Colorize(GetDamageLabel(damage.DamageType), GetDamageColor(damage.DamageType)));

        string parts = FormatBreakdown(damage, suffix);
        if (parts.Length > 0) line.Append($" <size=90%>{palette.Colorize($"({parts})", palette.Muted)}</size>");
        return line.ToString();
    }

    // Passives have no cooldown or cost, so zero values are left out rather than shown as "0s".
    private void AppendCosts(SkillData skill)
    {
        if (skill.CoolDown > 0f)
        {
            text.AppendLine(palette.Colorize($"{palette.StatIcon(StatType.Recharge)} Cooldown: {skill.CoolDown:0.##}s", palette.Recharge));
        }
        if (skill.ManaCost > 0f)
        {
            text.AppendLine(palette.Colorize($"{palette.StatIcon(StatType.Mana)} Mana Cost: {skill.ManaCost:0.##}", palette.Mana));
        }
        float? castTime = skill.GetCastTime();
        if (castTime.HasValue) text.AppendLine($"Cast Time: {castTime.Value:0.##}s");
    }

    private string FormatBreakdown(DamageEffect damage, string suffix)
    {
        breakdown.Clear();
        if (damage.BaseDamage != 0f) AppendPart($"{damage.BaseDamage:0.##}{suffix}");
        if (damage.DamageRatio != 0f) AppendPart($"{damage.DamageRatio * 100f:0.##}% {palette.Stat(StatType.Power)}");
        if (damage.PerLevelBonus != 0f) AppendPart($"{damage.PerLevelBonus:0.##} per level");
        return breakdown.ToString();
    }

    private void AppendPart(string part)
    {
        if (breakdown.Length > 0) breakdown.Append(" + ");
        breakdown.Append(part);
    }

    private string GetDamageLabel(DamageType type)
    {
        string label = type switch
        {
            DamageType.PercentMaxHealth or DamageType.PercentMaxHealthTrue => "Max Health Damage",
            DamageType.PercentMissingHealth or DamageType.PercentMissingHealthTrue => "Missing Health Damage",
            DamageType.PercentCurrentHealth or DamageType.PercentCurrentHealthTrue => "Current Health Damage",
            _ => "Damage"
        };
        return IsTrueDamage(type) ? "True " + label : label;
    }

    private bool IsTrueDamage(DamageType type)
    {
        return type is DamageType.True or DamageType.PercentMaxHealthTrue
            or DamageType.PercentMissingHealthTrue or DamageType.PercentCurrentHealthTrue;
    }

    private Color GetDamageColor(DamageType type) => type switch
    {
        DamageType.Flat => palette.PhysicalDamage,
        DamageType.True => palette.TrueDamage,
        _ => palette.PercentHealthDamage
    };
}
