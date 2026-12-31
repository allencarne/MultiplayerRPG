using System;

/// <summary>
/// Rules for the chat bubble over a player's head: which messages get one, how long it stays up,
/// how much text it shows, and how wide it grows.
/// </summary>
/// <remarks>
/// Plain C#, so it's tested without a scene. The ChatBubble component passes in its Inspector values.
/// Shorten the text before escaping it: escaping adds invisible characters that would count toward the limit.
/// </remarks>
public class ChatBubbleRules
{
    public const string Ellipsis = "\u2026";

    // A cut this close to the start would lose too much, so it cuts mid-word instead.
    private const float EarliestWordCut = 0.6f;

    private readonly float baseSeconds;
    private readonly float secondsPerCharacter;
    private readonly float maxSeconds;
    private readonly int maxCharacters;
    private readonly float minWidth;
    private readonly float maxWidth;
    private readonly float padding;

    /// <param name="baseSeconds">How long even a one-word bubble stays up.</param>
    /// <param name="secondsPerCharacter">Extra time per character, so longer messages can be read.</param>
    /// <param name="maxSeconds">The longest a bubble stays up.</param>
    /// <param name="maxCharacters">Longer messages are cut, with an ellipsis. The chat line keeps the whole message.</param>
    /// <param name="minWidth">The narrowest bubble, in the bubble canvas's units.</param>
    /// <param name="maxWidth">The widest bubble; longer text wraps onto more lines.</param>
    /// <param name="padding">Space between the text and each side of the bubble.</param>
    public ChatBubbleRules(float baseSeconds = 3f, float secondsPerCharacter = 0.06f, float maxSeconds = 8f,
        int maxCharacters = 120, float minWidth = 16f, float maxWidth = 80f, float padding = 3f)
    {
        this.baseSeconds = Math.Max(0f, baseSeconds);
        this.secondsPerCharacter = Math.Max(0f, secondsPerCharacter);
        this.maxSeconds = Math.Max(this.baseSeconds, maxSeconds);
        this.maxCharacters = Math.Max(Ellipsis.Length + 1, maxCharacters);
        this.padding = Math.Max(0f, padding);
        this.minWidth = Math.Max(0f, minWidth);
        this.maxWidth = Math.Max(this.minWidth, maxWidth);
    }

    /// <summary>Only Say gets a bubble: it's the channel for the people standing around you.</summary>
    public bool ShowsBubble(ChatCategory channel) => channel == ChatCategory.Say;

    /// <summary>How long a bubble with this text stays up, in seconds.</summary>
    public float DisplaySeconds(string text)
    {
        int length = text != null ? text.Length : 0;
        return Math.Min(maxSeconds, baseSeconds + secondsPerCharacter * length);
    }

    /// <summary>The text cut to fit the bubble, at a word break where it can be, with an ellipsis.</summary>
    /// <returns>The same string when it already fits.</returns>
    public string Shorten(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (text.Length <= maxCharacters) return text;

        int cut = maxCharacters - Ellipsis.Length;
        int space = text.LastIndexOf(' ', cut);
        if (space >= cut * EarliestWordCut) cut = space;
        // Cutting between the two halves of an emoji would leave half a character.
        if (cut > 0 && char.IsHighSurrogate(text[cut - 1])) cut--;
        return text.Substring(0, cut).TrimEnd() + Ellipsis;
    }

    /// <summary>The bubble's width for text that would like to be this wide on one line.</summary>
    public float BubbleWidth(float textWidth)
    {
        float wanted = Math.Max(0f, textWidth) + padding * 2f;
        return Math.Min(maxWidth, Math.Max(minWidth, wanted));
    }
}
