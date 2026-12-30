using System;
using UnityEngine;

/// <summary>
/// A map marker as the baker saw it: enough to draw it on the map while its scene isn't loaded.
/// In the loaded scene, the live MapMarker wins, so moved objects show where they really are.
/// </summary>
[Serializable]
public struct MapMarkerRecord
{
    public string Id;
    public MapMarkerKind Kind;
    public string DisplayName;
    public string Description;
    public Vector2 Position;
}
