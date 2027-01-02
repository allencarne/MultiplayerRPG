using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The rules of two-finger pinch zoom, kept apart from touch input so they can be tested. A finger that
/// lands on UI (a joystick, a skill button, a panel) belongs to that UI until it lifts, so pinching only
/// happens with exactly two fingers that started on the game world.
/// </summary>
public class PinchGesture
{
    // Closer than this and the spread ratio jumps around, so the pinch waits for the fingers to part.
    private const float MinDistance = 1f;

    private readonly HashSet<int> uiFingers = new HashSet<int>();
    private float lastDistance;

    public bool IsPinching { get; private set; }

    public void FingerDown(int fingerId, bool isOverUi)
    {
        if (isOverUi) uiFingers.Add(fingerId);
        else uiFingers.Remove(fingerId);
    }

    public void FingerUp(int fingerId) => uiFingers.Remove(fingerId);

    public bool IsWorldFinger(int fingerId) => !uiFingers.Contains(fingerId);

    /// <summary>
    /// Call once a frame with how many world fingers are down and where the first two are.
    /// Returns how much the fingers spread since last frame: above 1 is apart (zoom in), 1 is no change.
    /// </summary>
    public float Step(int worldFingerCount, Vector2 first, Vector2 second)
    {
        if (worldFingerCount != 2)
        {
            IsPinching = false;
            return 1f;
        }

        float distance = Vector2.Distance(first, second);
        bool hasLast = IsPinching && lastDistance >= MinDistance;
        IsPinching = true;
        float ratio = hasLast && distance >= MinDistance ? distance / lastDistance : 1f;
        lastDistance = distance;
        return ratio;
    }

    /// <summary>The camera's orthographic size after a spread, kept inside the zoom limits.</summary>
    public float SizeAfterSpread(float currentSize, float spread, float minSize, float maxSize)
    {
        if (spread <= 0f) return Mathf.Clamp(currentSize, minSize, maxSize);
        return Mathf.Clamp(currentSize / spread, minSize, maxSize);
    }
}
