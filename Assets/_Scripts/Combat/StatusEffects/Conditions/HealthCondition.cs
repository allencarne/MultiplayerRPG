using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Status Effects/Conditions/Health")]
public class HealthCondition : StatusCondition
{
    public enum Comparison { Below, AtOrAbove }

    [SerializeField] Comparison when = Comparison.Below;
    [Tooltip("Fraction of max health: 0.5 = 50%.")]
    [SerializeField, Range(0f, 1f)] float threshold = 0.5f;

    public override bool IsMet(StateMachine owner)
    {
        float max = owner.Stats.net_TotalHealth.Value;
        if (max <= 0f) return false;

        float fraction = owner.Stats.net_CurrentHealth.Value / max;
        return when == Comparison.Below ? fraction < threshold : fraction >= threshold;
    }

    public override Action Subscribe(StateMachine owner, Action onChanged)
    {
        void Handler(float previous, float current) => onChanged();

        owner.Stats.net_CurrentHealth.OnValueChanged += Handler;
        owner.Stats.net_TotalHealth.OnValueChanged += Handler;

        return () =>
        {
            owner.Stats.net_CurrentHealth.OnValueChanged -= Handler;
            owner.Stats.net_TotalHealth.OnValueChanged -= Handler;
        };
    }
}
