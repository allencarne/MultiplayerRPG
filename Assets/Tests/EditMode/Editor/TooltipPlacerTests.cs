using NUnit.Framework;
using UnityEngine;

public class TooltipPlacerTests
{
    // The HUD canvas is 640 x 360 UI pixels; 2 pixels are kept clear of each edge.
    private readonly Rect screen = new Rect(0f, 0f, 640f, 360f);
    private readonly Vector2 size = new Vector2(80f, 40f);
    private readonly TooltipPlacer placer = new TooltipPlacer(new Vector2(8f, 8f), 3f, 2f);

    [Test]
    public void PlaceAtPointer_GoesBelowAndRightOfTheCursor()
    {
        Assert.AreEqual(new Vector2(108f, 192f), placer.PlaceAtPointer(new Vector2(100f, 200f), size, screen));
    }

    [Test]
    public void PlaceAtPointer_FlipsLeftAtTheRightEdge()
    {
        Assert.AreEqual(new Vector2(512f, 192f), placer.PlaceAtPointer(new Vector2(600f, 200f), size, screen));
    }

    [Test]
    public void PlaceAtPointer_FlipsAboveAtTheBottomEdge()
    {
        Assert.AreEqual(new Vector2(108f, 78f), placer.PlaceAtPointer(new Vector2(100f, 30f), size, screen));
    }

    [Test]
    public void PlaceAtPointer_KeepsTheTopLeftOnScreenWhenBiggerThanTheScreen()
    {
        Vector2 huge = new Vector2(700f, 400f);
        Assert.AreEqual(new Vector2(2f, 358f), placer.PlaceAtPointer(new Vector2(100f, 200f), huge, screen),
            "The title and the start of the text are what matter most.");
    }

    [Test]
    public void PlaceAtPointer_RoundsToWholePixels()
    {
        Assert.AreEqual(new Vector2(108f, 193f), placer.PlaceAtPointer(new Vector2(100.4f, 200.6f), size, screen));
    }

    [Test]
    public void PlaceBesideTarget_GoesRightWithTopsLevel()
    {
        Rect slot = new Rect(100f, 150f, 20f, 20f);
        Assert.AreEqual(new Vector2(123f, 170f), placer.PlaceBesideTarget(slot, size, screen));
    }

    [Test]
    public void PlaceBesideTarget_FlipsLeftAtTheRightEdge()
    {
        Rect slot = new Rect(560f, 150f, 20f, 20f);
        Assert.AreEqual(new Vector2(477f, 170f), placer.PlaceBesideTarget(slot, size, screen));
    }

    [Test]
    public void PlaceBesideTarget_StaysInsideTopAndBottom()
    {
        Rect nearTop = new Rect(100f, 340f, 20f, 20f);
        Rect nearBottom = new Rect(100f, 0f, 20f, 20f);
        Assert.AreEqual(358f, placer.PlaceBesideTarget(nearTop, size, screen).y);
        Assert.AreEqual(42f, placer.PlaceBesideTarget(nearBottom, size, screen).y, "Its bottom stays 2 pixels above the edge.");
    }

    [Test]
    public void PlaceBesideTarget_UsesTheRoomierSideWhenNeitherFits()
    {
        Rect slot = new Rect(300f, 150f, 20f, 20f);
        Vector2 wide = new Vector2(600f, 40f);
        Assert.AreEqual(new Vector2(38f, 170f), placer.PlaceBesideTarget(slot, wide, screen),
            "Right has more room, then it's clamped to fit.");
    }
}
