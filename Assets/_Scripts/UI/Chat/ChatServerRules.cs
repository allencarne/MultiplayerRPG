using System;
using System.Collections.Generic;

/// <summary>
/// The server's chat rules for one player's messages: whether a message may go (spam limit, open
/// channel, a name to send under), cleaning its text, and who gets it. World goes to everyone, Say to
/// players in the same area, a whisper to one player.
/// </summary>
/// <remarks>
/// A modified client can skip anything the client checks, so these run on the server for every
/// message. Plain C#, so it's tested without a network.
/// </remarks>
public class ChatServerRules
{
    public const int MaxNameLength = 32;

    private readonly ChatRateLimiter limiter;
    private readonly ChatTextRules textRules;

    public ChatServerRules(ChatRateLimiter limiter, ChatTextRules textRules)
    {
        this.limiter = limiter ?? new ChatRateLimiter(5, 1d);
        this.textRules = textRules ?? new ChatTextRules();
    }

    /// <param name="senderName">The sender's name as the server has it, never as the client says.</param>
    /// <param name="now">The server's time in seconds.</param>
    public ChatServerDecision Check(ChatCategory channel, string senderName, string target, string text, double now)
    {
        if (!limiter.TrySend(now)) return new ChatServerDecision("You're sending messages too fast. Wait a moment.");
        if (string.IsNullOrWhiteSpace(senderName)) return new ChatServerDecision("Your name isn't set yet, so you can't chat.");
        if (!IsOpen(channel)) return new ChatServerDecision(IsPlayerChannel(channel) ? "That channel is coming soon." : "You can't send that kind of message.");

        string cleanText = textRules.CleanPlayerText(text);
        if (cleanText.Length == 0) return new ChatServerDecision(string.Empty);
        if (channel != ChatCategory.Whisper) return new ChatServerDecision(channel, string.Empty, cleanText);

        string cleanTarget = textRules.CleanPlayerText(target, MaxNameLength);
        if (cleanTarget.Length == 0) return new ChatServerDecision("Choose who to whisper: /w Name message");
        return new ChatServerDecision(channel, cleanTarget, cleanText);
    }

    /// <summary>Who gets a World or Say message: indexes into players, the sender included.</summary>
    public void PickRecipients(ChatCategory channel, int senderIndex, IReadOnlyList<ChatRecipient> players, List<int> into)
    {
        into.Clear();
        if (players == null || senderIndex < 0 || senderIndex >= players.Count) return;
        string senderArea = players[senderIndex].Area;
        for (int i = 0; i < players.Count; i++)
        {
            if (channel == ChatCategory.World || (channel == ChatCategory.Say && players[i].Area == senderArea)) into.Add(i);
        }
    }

    /// <returns>The index of the player a whisper is for, or -1 with the reason in refusal.</returns>
    /// <remarks>Names aren't unique yet, so the first player with the name gets it.</remarks>
    public int FindWhisperTarget(string target, int senderIndex, IReadOnlyList<ChatRecipient> players, out string refusal)
    {
        refusal = string.Empty;
        int found = -1;
        for (int i = 0; players != null && i < players.Count && found < 0; i++)
        {
            if (string.Equals(players[i].Name, target, StringComparison.OrdinalIgnoreCase)) found = i;
        }
        if (found < 0) refusal = $"{target} isn't online.";
        else if (found == senderIndex) refusal = "You can't whisper yourself.";
        return refusal.Length == 0 ? found : -1;
    }

    // Party and Guild need their systems first; Trade isn't open yet either.
    private bool IsOpen(ChatCategory channel) => channel == ChatCategory.Say || channel == ChatCategory.World || channel == ChatCategory.Whisper;

    private bool IsPlayerChannel(ChatCategory channel) => channel < ChatCategory.System;
}
