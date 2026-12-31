using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Masks listed words in player chat with asterisks, for the profanity filter setting. Whole words
/// only, ignoring case, so "class" is safe when "ass" is listed.
/// </summary>
/// <remarks>This only changes what this player sees. It isn't a moderation tool: the text arrives unchanged.</remarks>
public class ChatWordFilter
{
    private const char MaskCharacter = '*';

    private readonly HashSet<string> words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly StringBuilder builder = new StringBuilder(256);

    public ChatWordFilter(IEnumerable<string> listedWords)
    {
        if (listedWords == null) return;
        foreach (string word in listedWords)
        {
            if (!string.IsNullOrWhiteSpace(word)) words.Add(word.Trim());
        }
    }

    public int WordCount => words.Count;

    /// <summary>The text with each listed word replaced by asterisks of the same length. Returns the same string when nothing matched.</summary>
    public string Mask(string text)
    {
        if (string.IsNullOrEmpty(text) || words.Count == 0) return text ?? string.Empty;

        bool hasMasked = false;
        builder.Clear();
        int i = 0;
        while (i < text.Length)
        {
            if (!char.IsLetterOrDigit(text[i]))
            {
                builder.Append(text[i++]);
                continue;
            }
            int start = i;
            while (i < text.Length && char.IsLetterOrDigit(text[i])) i++;
            string word = text.Substring(start, i - start);
            if (words.Contains(word))
            {
                builder.Append(MaskCharacter, word.Length);
                hasMasked = true;
            }
            else builder.Append(word);
        }
        return hasMasked ? builder.ToString() : text;
    }
}
