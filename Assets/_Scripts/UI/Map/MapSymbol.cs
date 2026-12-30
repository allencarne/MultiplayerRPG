using UnityEngine;

/// <summary>A map symbol to paint into the picture: what it is and the ground area it covers, in world units.</summary>
public struct MapSymbol
{
    public MapFeatureLook Look;
    public Vector2 Center;
    public Vector2 Size;
}
