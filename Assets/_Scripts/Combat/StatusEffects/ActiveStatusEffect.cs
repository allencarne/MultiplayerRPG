using System.Collections.Generic;

// One effect currently on a character, with its stacks. Owns the stacking rules.
public class ActiveStatusEffect
{
    readonly List<TimedStack> timedStacks = new List<TimedStack>();

    public ActiveStatusEffect(StatusEffectDefinition definition)
    {
        Definition = definition;
    }

    public StatusEffectDefinition Definition { get; }

    // Phase 3 adds linked (condition-based) stacks to this count.
    public int StackCount => timedStacks.Count;

    // When the effect fully ends: the latest-ending stack. 0 when there are no timed stacks.
    public double EndTime => timedStacks.Count > 0 ? timedStacks[IndexOfLongestStack()].EndTime : 0d;
    public float Duration => timedStacks.Count > 0 ? timedStacks[IndexOfLongestStack()].Duration : 0f;
    public double NextExpiryTime => timedStacks.Count > 0 ? timedStacks[IndexOfShortestStack()].EndTime : double.MaxValue;

    // Returns true if anything changed. Duration is already capped at the definition's Max Duration.
    public bool ApplyTimed(int stacks, float duration, double now, ulong applierId)
    {
        switch (Definition.Stacking)
        {
            case StackingRule.Intensity: return AddIntensityStacks(stacks, duration, now, applierId);
            case StackingRule.Duration: return ExtendDuration(duration, now, applierId);
            case StackingRule.Refresh: return Refresh(duration, now, applierId);
            default: return false;
        }
    }

    public bool RemoveExpiredStacks(double now)
    {
        bool removedAny = false;
        for (int i = timedStacks.Count - 1; i >= 0; i--)
        {
            if (timedStacks[i].EndTime > now) continue;
            timedStacks.RemoveAt(i);
            removedAny = true;
        }
        return removedAny;
    }

    // When full, a new stack replaces the one with the least time left, but only if the new
    // one lasts longer (GW2). A weak, short application never pushes out a strong one.
    bool AddIntensityStacks(int stacks, float duration, double now, ulong applierId)
    {
        TimedStack newStack = new TimedStack(now + duration, duration, applierId);
        bool changed = false;

        for (int i = 0; i < stacks; i++)
        {
            if (StackCount < Definition.MaxStacks)
            {
                timedStacks.Add(newStack);
                changed = true;
                continue;
            }

            // Only timed stacks can be replaced; linked stacks (phase 3) are never pushed out.
            int shortest = IndexOfShortestStack();
            if (shortest < 0 || timedStacks[shortest].EndTime >= newStack.EndTime) break;

            timedStacks[shortest] = newStack;
            changed = true;
        }

        return changed;
    }

    bool ExtendDuration(float duration, double now, ulong applierId)
    {
        if (timedStacks.Count == 0)
        {
            timedStacks.Add(new TimedStack(now + duration, duration, applierId));
            return true;
        }

        double remaining = timedStacks[0].EndTime - now;
        float newRemaining = (float)System.Math.Min(remaining + duration, Definition.MaxDuration);
        if (newRemaining <= remaining) return false;

        timedStacks[0] = new TimedStack(now + newRemaining, newRemaining, applierId);
        return true;
    }

    // Keeps the longer timer and never adds, so repeated stuns can't chain into a stun-lock.
    bool Refresh(float duration, double now, ulong applierId)
    {
        if (timedStacks.Count > 0 && now + duration <= timedStacks[0].EndTime) return false;

        TimedStack stack = new TimedStack(now + duration, duration, applierId);
        if (timedStacks.Count == 0) timedStacks.Add(stack);
        else timedStacks[0] = stack;
        return true;
    }

    int IndexOfShortestStack()
    {
        int best = -1;
        for (int i = 0; i < timedStacks.Count; i++)
        {
            if (best < 0 || timedStacks[i].EndTime < timedStacks[best].EndTime) best = i;
        }
        return best;
    }

    int IndexOfLongestStack()
    {
        int best = -1;
        for (int i = 0; i < timedStacks.Count; i++)
        {
            if (best < 0 || timedStacks[i].EndTime > timedStacks[best].EndTime) best = i;
        }
        return best;
    }
}
