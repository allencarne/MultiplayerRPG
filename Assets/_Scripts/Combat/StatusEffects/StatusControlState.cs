// The control rules in plain C#, so EditMode tests can check them without a network.
// StatusEffectController keeps one and feeds it the combined flags of every active effect.
public sealed class StatusControlState
{
    const StatusControl NoMove = StatusControl.Stunned | StatusControl.Immobilized;
    const StatusControl NoCast = StatusControl.Stunned | StatusControl.Silenced;
    const StatusControl NoAttack = StatusControl.Stunned | StatusControl.Disarmed;

    public StatusControl Flags { get; private set; }

    public bool HasControl => (Flags & StatusControl.Stunned) == 0;
    public bool CanMove => (Flags & NoMove) == 0;
    public bool CanCast => (Flags & NoCast) == 0;
    public bool CanAttack => (Flags & NoAttack) == 0;

    // True when any of the given flags is active.
    public bool Has(StatusControl flags) => (Flags & flags) != 0;

    public bool IsBlocked(StatusEffectDefinition definition) => definition != null && Has(definition.BlockedBy);

    // Returns true only on a real change, so callers raise events once per change.
    public bool Set(StatusControl flags)
    {
        if (flags == Flags) return false;
        Flags = flags;
        return true;
    }
}
