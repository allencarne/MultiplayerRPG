using System;
using UnityEngine;

// A yes/no question about a character, such as "below 50% health". Status grants hold their
// stacks while it's true. Like PassiveTrigger, Subscribe returns the action that unsubscribes.
public abstract class StatusCondition : ScriptableObject
{
    public abstract bool IsMet(StateMachine owner);

    // Calls onChanged whenever the answer might have changed. Server only.
    public abstract Action Subscribe(StateMachine owner, Action onChanged);
}
