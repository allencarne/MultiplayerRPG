using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What one tooltip shows: a header (icon, title, subtitle), a body, a footer and action hints.
/// Any part left empty is hidden, so a one-line tooltip is just a title.
/// </summary>
/// <remarks>
/// Plain data, filled by builders and read by the tooltip view. The presenter keeps one instance and
/// clears it for each tooltip, so hovering doesn't allocate a new one every time.
/// Colours left null use the UI theme's own colours.
/// </remarks>
public class TooltipContent
{
    private readonly List<TooltipHint> hints = new List<TooltipHint>();

    public string Title { get; set; }
    /// <summary>Overrides the theme's title colour, such as an item's rarity. Null uses the theme.</summary>
    public Color? TitleColor { get; set; }
    public string Subtitle { get; set; }

    public Sprite Icon { get; set; }
    /// <summary>Multiplies the icon, such as red when the player can't use an item.</summary>
    public Color IconTint { get; set; } = Color.white;
    /// <summary>Fills the slot behind the icon, such as an item's rarity. Null keeps the theme's slot.</summary>
    public Color? IconBackground { get; set; }
    /// <summary>Tints the slot's border, such as an item's quality. Null keeps the theme's slot.</summary>
    public Color? IconBorder { get; set; }

    /// <summary>Rich text: stats, descriptions, requirements.</summary>
    public string Body { get; set; }
    /// <summary>Rich text under the body, such as the sell value.</summary>
    public string Footer { get; set; }
    /// <summary>Shows the footer in the theme's Accent colour, for a status worth noticing such as "Ready to turn in".</summary>
    public bool IsFooterHighlighted { get; set; }

    public IReadOnlyList<TooltipHint> Hints => hints;

    public bool HasHeader => !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Subtitle) || Icon != null;
    public bool IsEmpty => !HasHeader && string.IsNullOrEmpty(Body) && string.IsNullOrEmpty(Footer) && hints.Count == 0;

    public void AddHint(string control, string action) => hints.Add(new TooltipHint(control, action));

    public void Clear()
    {
        Title = null;
        TitleColor = null;
        Subtitle = null;
        Icon = null;
        IconTint = Color.white;
        IconBackground = null;
        IconBorder = null;
        Body = null;
        Footer = null;
        IsFooterHighlighted = false;
        hints.Clear();
    }
}
