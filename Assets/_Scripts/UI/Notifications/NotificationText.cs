using System;

/// <summary>The words on notification badges and callouts.</summary>
/// <remarks>Plain C#, so it's tested without Unity.</remarks>
public class NotificationText
{
    /// <summary>Shown on a badge whose channel has no meaningful count.</summary>
    public const string AttentionMark = "!";

    private readonly int maxBadgeCount;

    /// <param name="maxBadgeCount">Bigger counts show as this number with a plus, such as "9+", so the badge stays small.</param>
    public NotificationText(int maxBadgeCount = 9)
    {
        this.maxBadgeCount = Math.Max(1, maxBadgeCount);
    }

    /// <summary>The badge's label: the count, "9+" past the cap, or "!" when counts aren't shown.</summary>
    public string BadgeLabel(int count, bool showsCount)
    {
        if (!showsCount) return AttentionMark;
        if (count > maxBadgeCount) return maxBadgeCount + "+";
        return count.ToString();
    }

    /// <summary>
    /// The callout's sentence, such as "3 attribute points to spend". Messages put the count where
    /// they say "{0}"; a message without one is shown as it is.
    /// </summary>
    /// <param name="countColorHex">Optional colour for the count, such as "FFD84D", so it stands out.</param>
    public string Message(string singular, string plural, int count, string countColorHex = null)
    {
        string template = count == 1 || string.IsNullOrEmpty(plural) ? singular : plural;
        if (string.IsNullOrEmpty(template)) return string.Empty;
        if (!template.Contains("{0}")) return template;
        string shownCount = string.IsNullOrEmpty(countColorHex) ? count.ToString() : "<color=#" + countColorHex + ">" + count + "</color>";
        return template.Replace("{0}", shownCount);
    }
}
