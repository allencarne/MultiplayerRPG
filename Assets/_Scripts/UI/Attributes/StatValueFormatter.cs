using System.Text;
using UnityEngine;

/// <summary>
/// Builds the rich text for stat values, such as "4 (3 +1)": the total, then the base value muted
/// and each modifier coloured by where it comes from (gear, buffs, debuffs).
/// </summary>
/// <remarks>
/// Plain C# so the formatting can be unit tested. Reuses one StringBuilder, so keep one formatter per
/// panel and use it from the main thread only. Colours come from the UI theme's Keywords palette.
/// </remarks>
public class StatValueFormatter
{
    private const string ValueColumn = "<pos=48%>";

    private readonly StringBuilder builder = new StringBuilder(96);
    private UIKeywordPalette shownColors;

    public StatValueFormatter() => SetColors(new UIKeywordPalette());

    /// <summary>"#RRGGBB" for the base value.</summary>
    public string BaseColor { get; private set; }
    public string GearColor { get; private set; }
    public string BuffColor { get; private set; }
    public string DebuffColor { get; private set; }

    /// <summary>Takes the colours from a theme. Cheap to call on every refresh: it only rebuilds when the palette changes.</summary>
    public void SetColors(UIKeywordPalette colors)
    {
        if (colors == null || colors == shownColors) return;
        shownColors = colors;
        BaseColor = Hex(colors.Muted);
        GearColor = Hex(colors.FromGear);
        BuffColor = Hex(colors.StatIncrease);
        DebuffColor = Hex(colors.StatDecrease);
    }

    private string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

    /// <summary>The row text: "4" with no modifiers, "4 (3 +1)" with them.</summary>
    public string FormatValue(StatBreakdown breakdown, bool showPercent)
    {
        builder.Clear();
        AppendNumber(breakdown.Total);
        if (!HasModifiers(breakdown, showPercent)) return builder.ToString();

        builder.Append(" (<color=").Append(BaseColor).Append('>');
        AppendNumber(breakdown.Base);
        builder.Append("</color>");
        AppendModifiers(GearColor, breakdown.GearFlat, breakdown.GearPercent, showPercent);
        AppendModifiers(BuffColor, breakdown.BuffFlat, breakdown.BuffPercent, showPercent);
        AppendModifiers(DebuffColor, breakdown.DebuffFlat, breakdown.DebuffPercent, showPercent);
        builder.Append(')');
        return builder.ToString();
    }

    /// <summary>The tooltip's lines: base, then gear, buffs and debuffs when they're not zero, then the total.</summary>
    public string FormatBreakdown(StatBreakdown breakdown, bool showPercent)
    {
        builder.Clear();
        builder.Append("Base").Append(ValueColumn);
        AppendNumber(breakdown.Base);
        AppendLine("Gear", GearColor, breakdown.GearFlat, breakdown.GearPercent, showPercent);
        AppendLine("Buffs", BuffColor, breakdown.BuffFlat, breakdown.BuffPercent, showPercent);
        AppendLine("Debuffs", DebuffColor, breakdown.DebuffFlat, breakdown.DebuffPercent, showPercent);
        builder.Append("\nTotal").Append(ValueColumn).Append("<b>");
        AppendNumber(breakdown.Total);
        builder.Append("</b>");
        return builder.ToString();
    }

    /// <summary>"+0.02": what the points waiting to be applied will add.</summary>
    public string FormatIncrease(float amount)
    {
        builder.Clear();
        AppendSigned(amount);
        return builder.ToString();
    }

    /// <summary>"+1 per point".</summary>
    public string FormatPerPoint(float amountPerPoint) => FormatPerPoint(amountPerPoint, 0);

    /// <summary>"+0.01 per point", plus "+0.02 waiting to apply" on a second line while points are pending.</summary>
    public string FormatPerPoint(float amountPerPoint, int pendingPoints)
    {
        builder.Clear();
        AppendSigned(amountPerPoint);
        builder.Append(" per point");
        if (pendingPoints <= 0) return builder.ToString();

        builder.Append("\n<color=").Append(BuffColor).Append('>');
        AppendSigned(amountPerPoint * pendingPoints);
        builder.Append(" waiting to apply</color>");
        return builder.ToString();
    }

    private bool HasModifiers(StatBreakdown b, bool showPercent)
    {
        bool hasFlat = b.GearFlat != 0f || b.BuffFlat != 0f || b.DebuffFlat != 0f;
        bool hasPercent = b.GearPercent != 0f || b.BuffPercent != 0f || b.DebuffPercent != 0f;
        return hasFlat || (showPercent && hasPercent);
    }

    private void AppendModifiers(string color, float flat, float percent, bool showPercent)
    {
        if (flat != 0f) AppendColored(color, flat, false);
        if (showPercent && percent != 0f) AppendColored(color, percent, true);
    }

    private void AppendLine(string label, string color, float flat, float percent, bool showPercent)
    {
        bool showsPercent = showPercent && percent != 0f;
        if (flat == 0f && !showsPercent) return;
        builder.Append('\n').Append(label).Append(ValueColumn);
        int start = builder.Length;
        AppendModifiers(color, flat, percent, showPercent);
        if (builder[start] == ' ') builder.Remove(start, 1);
    }

    private void AppendColored(string color, float value, bool isPercent)
    {
        builder.Append(" <color=").Append(color).Append('>');
        if (isPercent) AppendPercent(value);
        else AppendSigned(value);
        builder.Append("</color>");
    }

    private void AppendNumber(float value) => builder.Append(value.ToString("0.##"));

    private void AppendSigned(float value) => builder.Append(value.ToString("+0.##;-0.##"));

    // Percent modifiers are stored as fractions: 0.05 is +5%.
    private void AppendPercent(float fraction)
    {
        float percent = fraction * 100f;
        builder.Append(percent % 1f == 0f ? percent.ToString("+0;-0") : percent.ToString("+0.0;-0.0")).Append('%');
    }
}
