using UnityEngine;

/// <summary>
/// A damped spring that chases a target value. Springs can be interrupted at any point and keep
/// their momentum, which is what makes hover and press feedback feel smooth rather than scripted.
/// Damping below 1 overshoots a little before settling (a "pop"); 1 settles without overshoot.
/// </summary>
public class UISpring
{
    private const float SettleThreshold = 0.001f;
    // Small fixed steps keep the spring stable and identical at any frame rate.
    private const float MaxStep = 1f / 120f;

    public float Value { get; private set; }
    public float Velocity { get; private set; }
    public bool IsMoving { get; private set; }

    /// <returns>True while the spring is still moving.</returns>
    public bool Step(float target, float frequency, float damping, float deltaTime)
    {
        if (!IsMoving && Mathf.Approximately(Value, target)) return false;

        float omega = frequency * 2f * Mathf.PI;
        float remaining = deltaTime;
        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, MaxStep);
            float acceleration = -omega * omega * (Value - target) - 2f * damping * omega * Velocity;
            Velocity += acceleration * step;
            Value += Velocity * step;
            remaining -= step;
        }

        IsMoving = Mathf.Abs(Value - target) > SettleThreshold || Mathf.Abs(Velocity) > SettleThreshold;
        if (!IsMoving)
        {
            Value = target;
            Velocity = 0f;
        }
        return IsMoving;
    }

    /// <summary>Adds a sudden push, for a "punch" that springs back on its own.</summary>
    public void Kick(float velocity)
    {
        Velocity += velocity;
        IsMoving = true;
    }

    public void Snap(float value)
    {
        Value = value;
        Velocity = 0f;
        IsMoving = false;
    }
}
