using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Reads every tile and sprite a map would show (active ones on the map's layers) in one scene, and
/// works out the area they cover and a fingerprint of them. The baker stores the fingerprint; comparing
/// a fresh one later tells whether the map picture is out of date.
/// </summary>
/// <remarks>Scans the whole scene, so it's for the Editor and for start-up checks, never per frame.</remarks>
public class MapSceneScanner
{
    private readonly Dictionary<TileBase, int> tileIds = new Dictionary<TileBase, int>();
    private StableHash hash;
    private Vector2 min;
    private Vector2 max;
    private MapSceneScan scan;

    public MapSceneScan Scan(Scene scene, LayerMask layers)
    {
        hash = new StableHash();
        tileIds.Clear();
        min = new Vector2(float.MaxValue, float.MaxValue);
        max = new Vector2(float.MinValue, float.MinValue);
        scan = new MapSceneScan();
        if (!scene.IsValid() || !scene.isLoaded) return scan;

        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            foreach (TilemapRenderer renderer in root.GetComponentsInChildren<TilemapRenderer>(false))
            {
                if (IsDrawn(renderer, layers)) AddTilemap(renderer);
            }
        }
        foreach (GameObject root in roots)
        {
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (IsDrawn(renderer, layers) && renderer.sprite != null) AddSprite(renderer);
            }
        }

        hash.Add(scan.TileCount);
        hash.Add(scan.SpriteCount);
        scan.Fingerprint = $"{hash}-{scan.TileCount}";
        if (scan.HasContent) scan.Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return scan;
    }

    private bool IsDrawn(Renderer renderer, LayerMask layers) =>
        renderer.enabled && (layers.value & (1 << renderer.gameObject.layer)) != 0;

    private void AddTilemap(TilemapRenderer renderer)
    {
        if (!renderer.TryGetComponent(out Tilemap tilemap)) return;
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
