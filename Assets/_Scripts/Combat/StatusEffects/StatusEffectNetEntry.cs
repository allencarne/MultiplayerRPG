using System;
using Unity.Netcode;

// What every client needs to show one active effect. Fields are ordered largest-first
// so the struct packs into 16 bytes; it's copied straight into network packets.
public struct StatusEffectNetEntry : INetworkSerializeByMemcpy, IEquatable<StatusEffectNetEntry>
{
    public double EndTime;          // server time when the last timed stack ends; 0 = no timer
    public float Duration;          // full length of that stack, for the icon's fill
    public ushort DefinitionIndex;  // position in the StatusEffectDatabase
    public byte Stacks;

    public bool Equals(StatusEffectNetEntry other)
    {
        return EndTime == other.EndTime && Duration == other.Duration
            && DefinitionIndex == other.DefinitionIndex && Stacks == other.Stacks;
    }

    public override bool Equals(object obj) => obj is StatusEffectNetEntry other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(EndTime, Duration, DefinitionIndex, Stacks);
}
