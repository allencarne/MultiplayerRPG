using NUnit.Framework;

public class InputGlyphMatcherTests
{
    // A tiny stand-in for the Input System's layout tree: DualShockGamepad is a Gamepad.
    private readonly InputGlyphMatcher matcher = new InputGlyphMatcher(
        (layout, baseLayout) => layout == "DualShockGamepad" && baseLayout == "Gamepad");

    private readonly InputGlyph[] glyphs =
    {
        new InputGlyph("Gamepad", "buttonSouth", "xa"),
        new InputGlyph("DualShockGamepad", "buttonSouth", "px"),
        new InputGlyph("Gamepad", "dpad", "dpad"),
        new InputGlyph("Gamepad", "dpad/up", "du"),
        new InputGlyph("Keyboard", "q", "q"),
    };

    [Test]
    public void Find_MatchesLayoutAndPath()
    {
        Assert.AreEqual("q", matcher.Find(glyphs, "Keyboard", "q").SpriteName);
    }

    [Test]
    public void Find_IgnoresCase()
    {
        Assert.AreEqual("q", matcher.Find(glyphs, "keyboard", "Q").SpriteName);
    }

    [Test]
    public void Find_BaseLayoutCoversDerivedPads()
    {
        InputGlyph[] onlyGamepad = { new InputGlyph("Gamepad", "buttonSouth", "xa") };
        Assert.AreEqual("xa", matcher.Find(onlyGamepad, "DualShockGamepad", "buttonSouth").SpriteName);
    }

    [Test]
    public void Find_MoreSpecificLayoutWins()
    {
        Assert.AreEqual("px", matcher.Find(glyphs, "DualShockGamepad", "buttonSouth").SpriteName);
        Assert.AreEqual("xa", matcher.Find(glyphs, "Gamepad", "buttonSouth").SpriteName);
    }

    [Test]
    public void Find_ParentPathCoversChildren_ButLongerPathWins()
    {
        Assert.AreEqual("du", matcher.Find(glyphs, "Gamepad", "dpad/up").SpriteName);
        Assert.AreEqual("dpad", matcher.Find(glyphs, "Gamepad", "dpad/left").SpriteName);
    }

    [Test]
    public void Find_PrefixWithoutSeparator_DoesNotMatch()
    {
        InputGlyph[] button = { new InputGlyph("Gamepad", "button", "x") };
        Assert.IsNull(matcher.Find(button, "Gamepad", "buttonSouth"));
    }

    [Test]
    public void Find_OtherDevice_DoesNotMatch()
    {
        Assert.IsNull(matcher.Find(glyphs, "Mouse", "q"));
    }

    [Test]
    public void Find_EmptyInput_ReturnsNull()
    {
        Assert.IsNull(matcher.Find(glyphs, null, "q"));
        Assert.IsNull(matcher.Find(glyphs, "Keyboard", ""));
        Assert.IsNull(matcher.Find(null, "Keyboard", "q"));
    }
}
