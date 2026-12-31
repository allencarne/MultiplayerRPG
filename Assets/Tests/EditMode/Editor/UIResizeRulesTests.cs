using NUnit.Framework;
using UnityEngine;

public class UIResizeRulesTests
{
    private readonly UIResizeRules rules = new UIResizeRules();

    [Test]
    public void SizeFromDrag_GrowsWhenTheGripMovesAway()
    {
        Vector2 start = new Vector2(100f, 50f);
        Assert.AreEqual(new Vector2(110f, 60f), rules.SizeFromDrag(start, new Vector2(10f, 10f), UIResizeCorner.TopRight));
        Assert.AreEqual(new Vector2(110f, 60f), rules.SizeFromDrag(start, new Vector2(-10f, 10f), UIResizeCorner.TopLeft));
        Assert.AreEqual(new Vector2(110f, 60f), rules.SizeFromDrag(start, new Vector2(-10f, -10f), UIResizeCorner.BottomLeft));
        Assert.AreEqual(new Vector2(90f, 40f), rules.SizeFromDrag(start, new Vector2(-10f, 10f), UIResizeCorner.BottomRight), "Dragging inward shrinks.");
    }

    [Test]
    public void ClampSize_HoldsBetweenMinMaxAndRoom()
    {
        Vector2 min = new Vector2(50f, 40f);
        Vector2 max = new Vector2(200f, 150f);
        Vector2 lots = new Vector2(1000f, 1000f);

        Assert.AreEqual(new Vector2(50f, 40f), rules.ClampSize(new Vector2(10f, 10f), min, max, lots));
        Assert.AreEqual(new Vector2(200f, 150f), rules.ClampSize(new Vector2(500f, 500f), min, max, lots));
        Assert.AreEqual(new Vector2(120f, 150f), rules.ClampSize(new Vector2(500f, 500f), min, max, new Vector2(120f, 1000f)), "The edge of the screen caps it.");
        Assert.AreEqual(new Vector2(50f, 40f), rules.ClampSize(new Vector2(500f, 500f), min, max, new Vector2(20f, 20f)), "Min wins over too little room.");
    }

    [Test]
    public void RoomToGrow_MeasuresToTheEdgesTheGripFaces()
    {
        Rect parent = new Rect(-320f, -180f, 640f, 360f);
        Vector2 bottomRightCorner = new Vector2(300f, -170f);

        Assert.AreEqual(new Vector2(620f, 350f), rules.RoomToGrow(parent, bottomRightCorner, UIResizeCorner.TopLeft));
        Assert.AreEqual(new Vector2(20f, 10f), rules.RoomToGrow(parent, bottomRightCorner, UIResizeCorner.BottomRight));
        Assert.AreEqual(0f, rules.RoomToGrow(parent, new Vector2(400f, 0f), UIResizeCorner.TopRight).x, "Already past the edge: no room.");
    }

    [Test]
    public void PositionKeepingFixedCorner_KeepsTheOppositeCornerStill()
    {
        Vector2 oldSize = new Vector2(100f, 60f);
        Vector2 newSize = new Vector2(140f, 80f);
        Vector2 centre = new Vector2(0.5f, 0.5f);

        // Centre pivot, growing up-left: the bottom-right corner (50, -30) must stay at (50, -30).
        Vector2 moved = rules.PositionKeepingFixedCorner(Vector2.zero, centre, UIResizeCorner.TopLeft, oldSize, newSize);
        Assert.AreEqual(new Vector2(-20f, 10f), moved);
        Assert.AreEqual(new Vector2(50f, -30f), moved + Vector2.Scale(new Vector2(1f, 0f) - centre, newSize));

        Vector2 bottomLeftPivot = Vector2.zero;
        Assert.AreEqual(Vector2.zero, rules.PositionKeepingFixedCorner(Vector2.zero, bottomLeftPivot, UIResizeCorner.TopRight, oldSize, newSize), "The pivot is the fixed corner, so nothing moves.");
    }

    [Test]
    public void SavedSize_RoundTripsAndRefusesDamage()
    {
        string saved = rules.FormatSize(new Vector2(162f, 92.5f));
        Assert.AreEqual("162,92.5", saved);
        Assert.IsTrue(rules.TryParseSize(saved, out Vector2 size));
        Assert.AreEqual(new Vector2(162f, 92.5f), size);

        Assert.IsFalse(rules.TryParseSize(null, out _));
        Assert.IsFalse(rules.TryParseSize("162", out _));
        Assert.IsFalse(rules.TryParseSize("a,b", out _));
        Assert.IsFalse(rules.TryParseSize("-5,10", out _));
        Assert.IsFalse(rules.TryParseSize("1,2,3", out _));
    }
}
