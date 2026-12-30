using UnityEngine;

/// <summary>What MapSceneScanner found: where the map's content is, and a fingerprint of it.</summary>
public struct MapSceneScan
{
    /// <summary>The world area covered by tiles and sprites on the map's layers, without padding.</summary>
    public Rect Bounds;
    /// <summary>Changes whenever a tile or map sprite is added, removed, moved or swapped.</summary>
    public string Fingerprint;
    public int TilemapCount;
    public int TileCount;
    public int SpriteCount;

    public bool HasContent => TileCount > 0 || SpriteCount > 0;
}
