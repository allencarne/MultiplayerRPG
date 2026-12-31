using NUnit.Framework;

public class ChatWordFilterTests
{
    private ChatWordFilter CreateFilter() => new ChatWordFilter(new[] { "darn", "heck", " " });

    [Test]
    public void Mask_ListedWord_ReplacedWithSameLengthAsterisks()
    {
        Assert.AreEqual("oh ****, again", CreateFilter().Mask("oh darn, again"));
    }

    [Test]
    public void Mask_IgnoresCase()
    {
        Assert.AreEqual("****!", CreateFilter().Mask("HeCk!"));
    }

    [Test]
    public void Mask_WordInsideLongerWord_Kept()
    {
        Assert.AreEqual("darned heckle", CreateFilter().Mask("darned heckle"));
    }

    [Test]
    public void Mask_NothingListed_ReturnsSameString()
    {
        const string text = "hello there";
        Assert.AreSame(text, CreateFilter().Mask(text));
    }

    [Test]
    public void Mask_NullOrEmpty_ReturnsEmpty()
    {
        Assert.AreEqual(string.Empty, CreateFilter().Mask(null));
        Assert.AreEqual(string.Empty, CreateFilter().Mask(string.Empty));
    }

    [Test]
    public void Constructor_SkipsBlankEntries()
    {
        Assert.AreEqual(2, CreateFilter().WordCount);
    }

    [Test]
    public void Mask_NullList_MasksNothing()
    {
        Assert.AreEqual("darn", new ChatWordFilter(null).Mask("darn"));
    }
}
