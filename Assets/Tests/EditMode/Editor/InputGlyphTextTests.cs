using NUnit.Framework;

public class InputGlyphTextTests
{
    [Test]
    public void Describe_SpriteGlyph_WritesATintedTag()
    {
        InputGlyphText text = new InputGlyphText(isTinted: true);
        Assert.AreEqual("<sprite name=\"q\" tint=1>", text.Describe(new InputGlyph("Keyboard", "q", "q"), "Q"));
    }

    [Test]
    public void Describe_Untinted_LeavesOutTint()
    {
        InputGlyphText text = new InputGlyphText(isTinted: false);
        Assert.AreEqual("<sprite name=\"lb\">", text.Describe(new InputGlyph("Gamepad", "leftShoulder", "lb"), "LB"));
    }

    [Test]
    public void Describe_SeveralNames_DrawSideBySide()
    {
        InputGlyphText text = new InputGlyphText(isTinted: false);
        Assert.AreEqual("<sprite name=\"ku\"><sprite name=\"kd\">", text.SpriteTags("ku  kd "));
    }

    [Test]
    public void Describe_NoSprite_UsesTheLabel()
    {
        InputGlyphText text = new InputGlyphText(isTinted: true);
        Assert.AreEqual("M4", text.Describe(new InputGlyph("Mouse", "backButton", "", "M4"), "Back"));
    }

    [Test]
    public void Describe_NoSpriteOrLabel_UsesTheFallback()
    {
        InputGlyphText text = new InputGlyphText(isTinted: true);
        Assert.AreEqual("Pause", text.Describe(new InputGlyph("Keyboard", "pause", ""), "Pause"));
        Assert.AreEqual("RMB", text.Describe(null, "RMB"));
        Assert.AreEqual(string.Empty, text.Describe(null, null));
    }
}
