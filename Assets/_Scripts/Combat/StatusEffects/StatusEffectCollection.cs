using System;
using System.Collections.Generic;

// Every status effect on one character. Time is passed in rather than read from Unity,
// so EditMode tests can control the clock.
public class StatusEffectCollection
{
    readonly List<ActiveStatusEffect> effects = new List<ActiveStatusEffect>();

    // Raised when an effect's stacks or timer change, including when it ends (0 stacks).
    // Listeners must not apply or remove effects from inside this event.
    public event Action<StatusEffectDefinition> EffectChanged;

    public int Count => effects.Count;

    // The earliest moment any stack expires, so Update can skip almost every frame.
    public double NextExpiryTime { get; private set; } = double.MaxValue;

    public ActiveStatusEffect Find(StatusEffectDefinition definition)
    {
        for (int i = 0; i < effects.Count; i++)
        {
            if (effects[i].Definition == definition) return effects[i];
        }
        return null;
    }

    public int GetStacks(StatusEffectDefinition definition)
    {
        ActiveStatusEffect effect = Find(definition);
        return effect != null ? effect.StackCount : 0;
    }

    public ActiveStatusEffect GetAt(int index) => effects[index];

    // Sets how many stacks one source holds (0 removes them). Linked stacks have no timer.
    public void SetLinkedStacks(StatusEffectDefinition definition, int linkKey, int stacks)
    {
        if (definition == null) return;

        ActiveStatusEffect effect = Find(definition);
        if (effect == null)
        {
            if (stacks <= 0) return;
            effect = new ActiveStatusEffect(definition);
            effects.Add(effect);
        }

        if (!effect.SetLinkedStacks(linkKey, stacks)) return;

        if (effect.IsEmpty) effects.Remove(effect);
        EffectChanged?.Invoke(definition);
    }

    // On death. Linked stacks stay: their source decides when they end.
    public void RemoveAllTimed()
    {
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            ActiveStatusEffect effect = effects[i];
            if (!effect.RemoveTimedStacks()) continue;

            if (effect.IsEmpty) effects.RemoveAt(i);
            EffectChanged?.Invoke(effect.Definition);
        }

        NextExpiryTime = double.MaxValue;
    }

    // When the character takes damage: ends effects marked Breaks On Damage (Incapacitate).
    // Linked stacks stay, because a passive owns those. Returns true if anything ended.
    public bool RemoveTimedBrokenByDamage()
    {
        bool removedAny = false;
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            ActiveStatusEffect effect = effects[i];
            if (!effect.Definition.BreaksOnDamage) continue;
            if (!effect.RemoveTimedStacks()) continue;

            if (effect.IsEmpty) effects.RemoveAt(i);
            EffectChanged?.Invoke(effect.Definition);
            removedAny = true;
        }

        if (removedAny) UpdateNextExpiryTime();
        return removedAny;
    }

    // One second of every over-time effect, added into amounts (indexed by PeriodicResource).
    public void AddPeriodicAmounts(IStatTotals stats, float[] amounts)
    {
        for (int i = 0; i < effects.Count; i++)
        {
            ActiveStatusEffect effect = effects[i];
            IReadOnlyList<StatusPeriodicEffect> periodic = effect.Definition.PeriodicEffects;

            for (int j = 0; j < periodic.Count; j++)
            {
                StatusPeriodicEffect tick = periodic[j];
                float statTotal = tick.UsesScaling ? stats.GetTotalValue(tick.ScalingStat) : 0f;
                amounts[(int)tick.Resource] += tick.GetAmount(effect.StackCount, statTotal);
            }
        }
    }

    public void ApplyTimed(StatusEffectDefinition definition, int stacks, float duration, double now, ulong applierId)
    {
        if (definition == null || stacks < 1 || !(duration > 0f)) return;

        float cappedDuration = Math.Min(duration, definition.MaxDuration);
        ActiveStatusEffect effect = Find(definition);
        if (effect == null)
        {
            effect = new ActiveStatusEffect(definition);
            effects.Add(effect);
        }

        if (!effect.ApplyTimed(stacks, cappedDuration, now, applierId)) return;

        UpdateNextExpiryTime();
        EffectChanged?.Invoke(definition);
    }

    public void RemoveExpired(double now)
    {
        if (now < NextExpiryTime) return;

        for (int i = effects.Count - 1; i >= 0; i--)
        {
            ActiveStatusEffect effect = effects[i];
            if (!effect.RemoveExpiredStacks(now)) continue;

            if (effect.IsEmpty) effects.RemoveAt(i);
            EffectChanged?.Invoke(effect.Definition);
        }

        UpdateNextExpiryTime();
    }

    public bool Remove(StatusEffectDefinition definition)
    {
        ActiveStatusEffect effect = Find(definition);
        if (effect == null) return false;

        effects.Remove(effect);
        UpdateNextExpiryTime();
        EffectChanged?.Invoke(definition);
        return true;
    }

    public void RemoveAll()
    {
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            StatusEffectDefinition definition = effects[i].Definition;
            effects.RemoveAt(i);
            EffectChanged?.Invoke(definition);
        }

        NextExpiryTime = double.MaxValue;
    }

    void UpdateNextExpiryTime()
    {
        double next = double.MaxValue;
        for (int i = 0; i < effects.Count; i++)
        {
            next = Math.Min(next, effects[i].NextExpiryTime);
        }
        NextExpiryTime = next;
    }
}
