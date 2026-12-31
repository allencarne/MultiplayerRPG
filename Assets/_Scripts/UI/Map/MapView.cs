using System;
using UnityEngine;

/// <summary>
/// Something that shows a map picture at a zoom: the full world map or a minimap. Marker layers
/// listen to it to fade markers in and out by zoom.
/// </summary>
public abstract class MapView : MonoBehaviour
{
    /// <summary>Raised when the zoom (or, for the world map, the view) changes.</summary>
    public event Action ViewChanged;

    /// <summary>UI pixels per world unit.</summary>
    public abstract float Zoom { get; }

    protected void RaiseViewChanged() => ViewChanged?.Invoke();
}
