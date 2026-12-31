using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// What the map needs to know about one totem: where it is, and how its event is going. Small on
/// purpose (about 90 bytes), and only sent when it changes: a totem appears, its event starts, an enemy
/// dies, it ends. The time left isn't sent every second: clients work it out from EndsAt.
/// </summary>
public struct MapEventSummary : INetworkSerializable, IEquatable<MapEventSummary>
{
    /// <summary>The totem's NetworkObjectId.</summary>
    public ulong Id;
    public Vector2 Position;
    public FixedString64Bytes Name;
    public int Progress;
    /// <summary>0 while the totem waits for someone to start its event.</summary>
    public int Goal;
    /// <summary>Server time (NetworkManager.ServerTime.Time) when the event runs out; 0 before it starts.</summary>
    public double EndsAt;

    public bool IsRunning => Goal > 0;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Id);
        serializer.SerializeValue(ref Position);
        serializer.SerializeValue(ref Name);
        serializer.SerializeValue(ref Progress);
        serializer.SerializeValue(ref Goal);
        serializer.SerializeValue(ref EndsAt);
    }

    public bool Equals(MapEventSummary other) => Id == other.Id && Position == other.Position && Name.Equals(other.Name)
        && Progress == other.Progress && Goal == other.Goal && EndsAt.Equals(other.EndsAt);

    public override bool Equals(object obj) => obj is MapEventSummary other && Equals(other);

    public override int GetHashCode() => Id.GetHashCode();
}
