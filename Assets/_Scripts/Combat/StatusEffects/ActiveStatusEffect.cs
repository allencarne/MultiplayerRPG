using System;
using System.Collections.Generic;

// One effect currently on a character, with its stacks. Owns the stacking rules.
// Timed stacks run out on their own. Linked stacks have no timer: each belongs to a source
// (a passive grant, a champion roll) that sets and removes them.
public class ActiveStatusEffect
{
    readonly List<TimedStack> timedStacks = new List<TimedStack>();
    readonly List<LinkedStack> linkedStacks = new List<LinkedStack>();
    int linkedTotal;

    public ActiveStatusEffect(StatusEffectDefinition definition)
    {
        Definition = definition;
    }

    public StatusEffectDefinition Definition { get; }

    // Timed and linked stacks share the cap. If a source adds linked stacks while the effect is
    // already full, the extra timed stacks stay but don't count until some run out.
    public int StackCount => Math.Min(RawStackCount, Definition.MaxStacks);
    public int LinkedStackCount => linkedTotal;
    public bool IsEmpty => timedStacks.Count == 0 && linkedTotal == 0;
    int RawStackCount => timedStacks.Count + linkedTotal;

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

    // Sets how many stacks one source holds; 0 removes them. Returns true if anything changed.
    public bool SetLinkedStacks(int linkKey, int stacks)
    {
        stacks = Math.Max(0, stacks);
        int index = IndexOfLink(linkKey);
        int current = index >= 0 ? linkedStacks[index].Stacks : 0;
        if (stacks == current) return false;

        if (stacks == 0) linkedStacks.RemoveAt(index);
        else if (index >= 0) linkedStacks[index] = new LinkedStack(linkKey, stacks);
        else linkedStacks.Add(new LinkedStack(linkKey, stacks));

        linkedTotal += stacks - current;
        return true;
    }

    public bool RemoveTimedStacks()
    {
        if (timedStacks.Count == 0) return false;
        timedStacks.Clear();
        return true;
    }

    // When full, a new stack replaces the one with the least time left, but only if the new
    // one lasts longer (GW2). A weak, short application never pushes out a strong one.
    bool AddIntensityStacks(int stacks, float duration, double now, ulong applierId)
    {
        TimedStack newStack = new TimedStack(now + duration, duration, applierId);
        bool changed = false;

        for (int i = 0; i < stacks; i++)
        {
            if (RawStackCount < Definition.MaxStacks)
            {
                timedStacks.Add(newStack);
                changed = true;
                continue;
            }

            // Only timed stacks can be replaced; linked stacks are never pushed out.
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

    int IndexOfLink(int linkKey)
    {
        for (int i = 0; i < linkedStacks.Count; i++)
        {
            if (linkedStacks[i].LinkKey == linkKey) return i;
        }
        return -1;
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
