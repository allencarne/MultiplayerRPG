using System.Collections.Generic;
using UnityEngine;

/// <summary>Works out which named area the player is in: the nearest Area marker.</summary>
public class MapAreaLocator
{
    /// <returns>The nearest area's name, or null if the map has no Area markers.</returns>
    public string FindArea(IReadOnlyList<MapMarkerRecord> markers, Vector2 position)
    {
        string nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < markers.Count; i++)
        {
            if (markers[i].Kind != MapMarkerKind.Area) continue;
            float distance = (markers[i].Position - position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = markers[i].DisplayName;
        }
        return nearest;
    }
}
