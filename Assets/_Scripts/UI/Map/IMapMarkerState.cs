using System;

/// <summary>
/// Something on the map that the local player can finish, such as a statue prayed at or a chest opened.
/// Put it on the same object as the MapMarker (or a parent), and the map shows its icon as done.
/// </summary>
public interface IMapMarkerState
{
    bool IsCompleted { get; }

    /// <summary>Raised when IsCompleted changes, so open maps update their icons straight away.</summary>
    event Action StateChanged;
}
