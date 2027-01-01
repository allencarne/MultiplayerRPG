using System.Text;

/// <summary>
/// Turns a glyph into text for a TMP label: sprite tags when it has art, else its label, else the
/// Input System's own name for the control.
/// </summary>
/// <remarks>
/// The tags name only the sprite, not the asset: a tag that names an asset makes TMP look for it in a
/// Resources folder. The label is handed the sprite asset instead (InputGlyphSet.PrepareLabel).
/// </remarks>
public class InputGlyphText
{
    private readonly bool isTinted;
    private readonly StringBuilder tags = new StringBuilder();

    /// <param name="isTinted">Draw sprites in the text's colour, so a label can dim or tint its key.</param>
    public InputGlyphText(bool isTinted)
    {
        this.isTinted = isTinted;
    }

    public string Describe(InputGlyph glyph, string fallback)
    {
        if (glyph == null) return fallback ?? string.Empty;
        if (!string.IsNullOrEmpty(glyph.SpriteName)) return SpriteTags(glyph.SpriteName);
        return !string.IsNullOrEmpty(glyph.Label) ? glyph.Label : fallback ?? string.Empty;
    }

    // Several space-separated names draw several sprites in a row, e.g. the four arrow keys.
    public string SpriteTags(string spriteNames)
    {
        tags.Clear();
        int start = 0;
        for (int i = 0; i <= spriteNames.Length; i++)
        {
            if (i < spriteNames.Length && spriteNames[i] != ' ') continue;
            if (i > start) AppendTag(spriteNames, start, i - start);
            start = i + 1;
        }
        return tags.ToString();
    }

    private void AppendTag(string names, int start, int length)
    {
        tags.Append("<sprite name=\"").Append(names, start, length).Append('"');
        if (isTinted) tags.Append(" tint=1");
        tags.Append('>');
    }
}
