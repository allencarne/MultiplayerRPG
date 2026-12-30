using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Finds everything a scene's map would show (the active tilemaps and sprites under MapFeature
/// components) and works out the area they cover and a fingerprint of them. The baker stores the
/// fingerprint; comparing a fresh one later tells whether the map picture is out of date.
/// </summary>
/// <remarks>Scans the whole scene, so it's for the Editor and for start-up checks, never per frame.</remarks>
public class MapSceneScanner
{
    // Every prefab in the project names its drop shadow sprite this.
    private const string DropShadowName = "Shadow";

    private readonly Dictionary<TileBase, int> tileIds = new Dictionary<TileBase, int>();
    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<MapSymbol> symbols = new List<MapSymbol>();
    private readonly HashSet<Renderer> seen = new HashSet<Renderer>();
    private readonly MapFootprintFinder footprints = new MapFootprintFinder();
    private StableHash hash;
    private Vector2 min;
    private Vector2 max;
    private MapSceneScan scan;

    /// <summary>The renderers the last Scan found: what the baker draws as sprites.</summary>
    public IReadOnlyList<Renderer> Renderers => renderers;

    /// <summary>The features the last Scan found that are drawn as symbols instead.</summary>
    public IReadOnlyList<MapSymbol> Symbols => symbols;

    public MapSceneScan Scan(Scene scene, bool includesDropShadows)
    {
        Begin();
        if (!scene.IsValid() || !scene.isLoaded) return scan;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MapFeature feature in root.GetComponentsInChildren<MapFeature>(false))
            {
                if (feature.DrawAs == MapFeatureLook.Sprites) AddFeature(feature, includesDropShadows);
                else AddSymbol(feature);
            }
        }
        hash.Add(scan.TileCount);
        hash.Add(scan.SpriteCount);
        hash.Add(scan.SymbolCount);
        hash.Add(includesDropShadows ? 1 : 0);
        scan.Fingerprint = $"{hash}-{scan.TileCount}";
        if (scan.HasContent) scan.Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return scan;
    }

    private void Begin()
    {
        hash = new StableHash();
        tileIds.Clear();
        renderers.Clear();
        symbols.Clear();
        seen.Clear();
        min = new Vector2(float.MaxValue, float.MaxValue);
        max = new Vector2(float.MinValue, float.MinValue);
        scan = new MapSceneScan();
    }

    private void AddFeature(MapFeature feature, bool includesDropShadows)
    {
        foreach (Renderer renderer in feature.GetComponentsInChildren<Renderer>(false))
        {
            // A feature inside another feature would otherwise be counted twice.
            if (!renderer.enabled || !seen.Add(renderer)) continue;
            if (renderer is TilemapRenderer tiles) AddTilemap(tiles);
            else if (renderer is SpriteRenderer sprite && sprite.sprite != null && (includesDropShadows || sprite.name != DropShadowName)) AddSprite(sprite);
        }
    }

    private void AddSymbol(MapFeature feature)
    {
        // Its sprites are claimed, so a feature nested inside doesn't draw them as well.
        foreach (Renderer renderer in feature.GetComponentsInChildren<Renderer>(false)) seen.Add(renderer);
        if (!footprints.TryFind(feature, out MapSymbol symbol)) return;
        symbols.Add(symbol);
        scan.SymbolCount++;
        hash.Add((int)symbol.Look);
        hash.Add(symbol.Center);
        hash.Add(symbol.Size);
        Encapsulate(symbol.Center - symbol.Size * 0.5f);
        Encapsulate(symbol.Center + symbol.Size * 0.5f);
    }

    private void AddTilemap(TilemapRenderer renderer)
    {
        if (!renderer.TryGetComponent(out Tilemap tilemap)) return;
        renderers.Add(renderer);
        scan.TilemapCount++;
        hash.Add(tilemap.name);
        hash.Add(renderer.sortingLayerID);
        hash.Add(renderer.sortingOrder);
        hash.Add(tilemap.color);
        hash.Add(tilemap.transform.position);

        BoundsInt cells = tilemap.cellBounds;
        TileBase[] tiles = tilemap.GetTilesBlock(cells);
        Vector3Int minCell = new Vector3Int(int.MaxValue, int.MaxValue, 0);
        Vector3Int maxCell = new Vector3Int(int.MinValue, int.MinValue, 0);
        int width = Mathf.Max(1, cells.size.x);
        int height = Mathf.Max(1, cells.size.y);
        for (int i = 0; i < tiles.Length; i++)
        {
            if (tiles[i] == null) continue;
            int x = cells.xMin + i % width;
            int y = cells.yMin + i / width % height;
            hash.Add(x);
            hash.Add(y);
            hash.Add(GetTileId(tiles[i]));
            scan.TileCount++;
            minCell = Vector3Int.Min(minCell, new Vector3Int(x, y, 0));
            maxCell = Vector3Int.Max(maxCell, new Vector3Int(x, y, 0));
        }
        if (minCell.x == int.MaxValue) return;
        // A cell's world position is its lower-left corner, so the far edge is one cell further.
        Encapsulate(tilemap.CellToWorld(minCell));
        Encapsulate(tilemap.CellToWorld(maxCell + new Vector3Int(1, 1, 0)));
    }

    private void AddSprite(SpriteRenderer renderer)
    {
        renderers.Add(renderer);
        scan.SpriteCount++;
        hash.Add(renderer.sprite.name);
        hash.Add(renderer.transform.position);
        hash.Add(renderer.transform.lossyScale);
        hash.Add(renderer.sortingOrder);
        hash.Add(renderer.flipX ? 1 : 0);
        hash.Add(renderer.flipY ? 1 : 0);
        Bounds bounds = renderer.bounds;
        Encapsulate(bounds.min);
        Encapsulate(bounds.max);
    }

    // Tiles are compared by asset name, which stays the same between sessions; instance ids don't.
    private int GetTileId(TileBase tile)
    {
        if (tileIds.TryGetValue(tile, out int id)) return id;
        StableHash nameHash = new StableHash();
        nameHash.Add(tile.name);
        id = (int)nameHash.Value;
        tileIds.Add(tile, id);
        return id;
    }

    private void Encapsulate(Vector3 point)
    {
        min = Vector2.Min(min, point);
        max = Vector2.Max(max, point);
    }
}
