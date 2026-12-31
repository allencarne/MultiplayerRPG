using System;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// Builds the TextMeshPro text for one chat line, such as "[14:05] [World] Doran: anyone selling ore? (x2)".
/// The player's name is a link ("player:Doran") the chat window turns into a whisper when clicked.
/// </summary>
public class ChatLineFormatter
{
    public const string PlayerLinkPrefix = "player:";
    public const string OutgoingPrefix = "To ";

    private readonly ChatTextRules textRules;
    private readonly StringBuilder builder = new StringBuilder(256);

    public ChatLineFormatter(ChatTextRules textRules)
    {
        this.textRules = textRules ?? new ChatTextRules();
    }

    /// <param name="wordFilter">Masks words in player chat when given; null shows player text as sent.</param>
    public string Format(ChatMessage message, ChatCategoryStyle style, ChatLineOptions options, ChatWordFilter wordFilter = null)
    {
        if (message == null) return string.Empty;
        string text = style.IsPlayerChat && wordFilter != null ? wordFilter.Mask(message.Text) : message.Text;

        builder.Clear();
        builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(style.Color)).Append('>');
        if (options.ShowTimestamp) AppendTimestamp(message.ReceivedAt, options);
        if (options.ShowChannelName && style.ShortName.Length > 0) builder.Append('[').Append(style.ShortName).Append("] ");
        if (message.HasPlayer) AppendPlayer(message);
        builder.Append(style.IsPlayerChat ? textRules.EscapeRichText(text) : text);
        if (message.RepeatCount > 1) builder.Append(" (x").Append(message.RepeatCount.ToString(CultureInfo.InvariantCulture)).Append(')');
        builder.Append("</color>");
        return builder.ToString();
    }

    /// <summary>"14:05" on a 24 hour clock, "2:05 PM" on a 12 hour one.</summary>
    public string FormatTime(DateTime time, bool use24HourClock)
    {
        return time.ToString(use24HourClock ? "HH:mm" : "h:mm tt", CultureInfo.InvariantCulture);
    }

    /// <summary>The player name in a link id from a clicked line, or empty if the link isn't a player link.</summary>
    public string ReadPlayerLink(string linkId)
    {
        if (string.IsNullOrEmpty(linkId) || !linkId.StartsWith(PlayerLinkPrefix, StringComparison.Ordinal)) return string.Empty;
        return linkId.Substring(PlayerLinkPrefix.Length);
    }

    private void AppendTimestamp(DateTime time, ChatLineOptions options)
    {
        builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(options.TimestampColor)).Append(">[")
            .Append(FormatTime(time, options.Use24HourClock)).Append("]</color> ");
    }

    // Player names come from the client that chose them, so they are escaped like any player text.
    private void AppendPlayer(ChatMessage message)
    {
        if (message.IsOutgoing) builder.Append(OutgoingPrefix);
        builder.Append("<link=\"").Append(PlayerLinkPrefix).Append(textRules.ToLinkId(message.PlayerName)).Append("\">")
            .Append(textRules.EscapeRichText(message.PlayerName)).Append("</link>: ");
    }
}
