using NUnit.Framework;
using UnityEngine;

public class PinchGestureTests
{
    private const float Tolerance = 0.0001f;

    [Test]
    public void FirstFrameOfPinch_DoesNotZoom()
    {
        PinchGesture pinch = new PinchGesture();
        Assert.AreEqual(1f, pinch.Step(2, Vector2.zero, new Vector2(100f, 0f)), Tolerance);
        Assert.IsTrue(pinch.IsPinching);
    }

    [Test]
    public void FingersSpreading_ReturnsRatioAboveOne()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.Step(2, Vector2.zero, new Vector2(100f, 0f));
        Assert.AreEqual(1.5f, pinch.Step(2, Vector2.zero, new Vector2(150f, 0f)), Tolerance);
    }

    [Test]
    public void FingersClosing_ReturnsRatioBelowOne()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.Step(2, Vector2.zero, new Vector2(200f, 0f));
        Assert.AreEqual(0.5f, pinch.Step(2, Vector2.zero, new Vector2(100f, 0f)), Tolerance);
    }

    [Test]
    public void OneOrThreeFingers_StopsThePinch()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.Step(2, Vector2.zero, new Vector2(100f, 0f));
        Assert.AreEqual(1f, pinch.Step(1, Vector2.zero, Vector2.zero), Tolerance);
        Assert.IsFalse(pinch.IsPinching);
        Assert.AreEqual(1f, pinch.Step(3, Vector2.zero, new Vector2(300f, 0f)), Tolerance);
    }

    [Test]
    public void AfterALiftedFinger_NewPinchStartsFresh()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.Step(2, Vector2.zero, new Vector2(100f, 0f));
        pinch.Step(1, Vector2.zero, Vector2.zero);
        Assert.AreEqual(1f, pinch.Step(2, Vector2.zero, new Vector2(400f, 0f)), Tolerance);
    }

    [Test]
    public void FingersOnTopOfEachOther_DoNotDivideByZero()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.Step(2, Vector2.zero, Vector2.zero);
        Assert.AreEqual(1f, pinch.Step(2, Vector2.zero, new Vector2(50f, 0f)), Tolerance);
    }

    [Test]
    public void FingerThatLandsOnUi_IsNotAWorldFinger_UntilItLifts()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.FingerDown(3, true);
        Assert.IsFalse(pinch.IsWorldFinger(3));
        pinch.FingerUp(3);
        Assert.IsTrue(pinch.IsWorldFinger(3));
    }

    [Test]
    public void FingerThatLandsOnWorld_IsAWorldFinger()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.FingerDown(1, false);
        Assert.IsTrue(pinch.IsWorldFinger(1));
    }

    [Test]
    public void ReusedFingerId_TakesTheNewTouchPlace()
    {
        PinchGesture pinch = new PinchGesture();
        pinch.FingerDown(5, true);
        pinch.FingerDown(5, false);
        Assert.IsTrue(pinch.IsWorldFinger(5));
    }

    [Test]
    public void SizeAfterSpread_SpreadingZoomsIn_WithinLimits()
    {
        PinchGesture pinch = new PinchGesture();
        Assert.AreEqual(5.25f, pinch.SizeAfterSpread(10f, 2f, 5.25f, 15.25f), Tolerance);
        Assert.AreEqual(8f, pinch.SizeAfterSpread(10f, 1.25f, 5.25f, 15.25f), Tolerance);
    }

    [Test]
    public void SizeAfterSpread_ClosingZoomsOut_WithinLimits()
    {
        PinchGesture pinch = new PinchGesture();
        Assert.AreEqual(12.5f, pinch.SizeAfterSpread(10f, 0.8f, 5.25f, 15.25f), Tolerance);
        Assert.AreEqual(15.25f, pinch.SizeAfterSpread(10f, 0.25f, 5.25f, 15.25f), Tolerance);
    }

    [Test]
    public void SizeAfterSpread_BadSpread_OnlyClamps()
    {
        PinchGesture pinch = new PinchGesture();
        Assert.AreEqual(10f, pinch.SizeAfterSpread(10f, 0f, 5.25f, 15.25f), Tolerance);
        Assert.AreEqual(15.25f, pinch.SizeAfterSpread(20f, -1f, 5.25f, 15.25f), Tolerance);
    }
}
