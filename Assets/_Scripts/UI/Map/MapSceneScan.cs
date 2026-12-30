using UnityEngine;

/// <summary>What MapSceneScanner found: where the map's content is, and a fingerprint of it.</summary>
public struct MapSceneScan
{
    /// <summary>The world area covered by the map features, without padding.</summary>
    public Rect Bounds;
    /// <summary>Changes whenever a map feature is added, removed, moved or swapped.</summary>
    public string Fingerprint;
    public int TilemapCount;
    public int TileCount;
    public int SpriteCount;
    public int SymbolCount;

    public bool HasContent => TileCount > 0 || SpriteCount > 0 || SymbolCount > 0;
}
