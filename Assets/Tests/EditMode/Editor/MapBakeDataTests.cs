using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class MapBakeDataTests
{
    private const int GroundLayer = 9;

    private Scene scene;
    private Tilemap tilemap;
    private Tile sand;
    private Tile grass;

    [SetUp]
    public void CreateScene()
    {
        scene = EditorSceneManager.NewPreviewScene();
        GameObject grid = new GameObject("Grid", typeof(Grid));
        SceneManager.MoveGameObjectToScene(grid, scene);
        GameObject map = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer)) { layer = GroundLayer };
        map.transform.SetParent(grid.transform, false);
        tilemap = map.GetComponent<Tilemap>();
        sand = ScriptableObject.CreateInstance<Tile>();
        sand.name = "Sand";
        grass = ScriptableObject.CreateInstance<Tile>();
        grass.name = "Grass";
    }

    [TearDown]
    public void CloseScene()
    {
        EditorSceneManager.ClosePreviewScene(scene);
        Object.DestroyImmediate(sand);
        Object.DestroyImmediate(grass);
    }

    private MapSceneScan Scan() => new MapSceneScanner().Scan(scene, 1 << GroundLayer);

    [Test]
    public void Scan_BoundsCoverEveryTileEdgeToEdge()
    {
        tilemap.SetTile(new Vector3Int(-2, 1, 0), sand);
        tilemap.SetTile(new Vector3Int(4, 5, 0), sand);

        MapSceneScan scan = Scan();

        Assert.AreEqual(Rect.MinMaxRect(-2f, 1f, 5f, 6f), scan.Bounds);
        Assert.AreEqual(2, scan.TileCount);
    }

    [Test]
    public void Scan_SameTilesGiveTheSameFingerprint()
    {
        tilemap.SetTile(new Vector3Int(0, 0, 0), sand);
        Assert.AreEqual(Scan().Fingerprint, Scan().Fingerprint);
    }

    [Test]
    public void Scan_SwappingATileChangesTheFingerprint()
    {
        tilemap.SetTile(new Vector3Int(0, 0, 0), sand);
        string before = Scan().Fingerprint;
        tilemap.SetTile(new Vector3Int(0, 0, 0), grass);
        Assert.AreNotEqual(before, Scan().Fingerprint);
    }

    [Test]
    public void Scan_MovingATileChangesTheFingerprint()
    {
        tilemap.SetTile(new Vector3Int(0, 0, 0), sand);
        string before = Scan().Fingerprint;
        tilemap.SetTile(new Vector3Int(0, 0, 0), null);
        tilemap.SetTile(new Vector3Int(1, 0, 0), sand);
        Assert.AreNotEqual(before, Scan().Fingerprint);
    }

    [Test]
    public void Scan_IgnoresTilemapsOffTheMapLayers()
    {
        tilemap.SetTile(new Vector3Int(0, 0, 0), sand);
        tilemap.gameObject.layer = 0;
        Assert.IsFalse(Scan().HasContent);
    }

    [Test]
    public void StableHash_DependsOnOrder()
    {
        StableHash first = new StableHash();
        first.Add(1);
        first.Add(2);
        StableHash second = new StableHash();
        second.Add(2);
        second.Add(1);
        Assert.AreNotEqual(first.Value, second.Value);
    }

    [Test]
    public void StableHash_IgnoresFloatNoise()
    {
        StableHash first = new StableHash();
        first.Add(3.0001f);
        StableHash second = new StableHash();
        second.Add(2.9999f);
        Assert.AreEqual(first.Value, second.Value);
    }

    [Test]
    public void Definition_ConvertsBetweenWorldAndPicture()
    {
        MapDefinition definition = ScriptableObject.CreateInstance<MapDefinition>();
        definition.StoreBake(null, Rect.MinMaxRect(-10f, 0f, 30f, 20f), new List<MapMarkerRecord>(), "x", "now");

        Assert.AreEqual(new Vector2(0.25f, 0.5f), definition.WorldToNormalized(new Vector2(0f, 10f)));
        Assert.AreEqual(new Vector2(0f, 10f), definition.NormalizedToWorld(new Vector2(0.25f, 0.5f)));
        Object.DestroyImmediate(definition);
    }

    [Test]
    public void Definition_CountsMarkersOfAKind()
    {
        MapDefinition definition = ScriptableObject.CreateInstance<MapDefinition>();
        List<MapMarkerRecord> markers = new List<MapMarkerRecord>
        {
            new MapMarkerRecord { Kind = MapMarkerKind.Statue },
            new MapMarkerRecord { Kind = MapMarkerKind.Statue },
            new MapMarkerRecord { Kind = MapMarkerKind.Area },
        };
        definition.StoreBake(null, new Rect(0f, 0f, 1f, 1f), markers, "x", "now");

        Assert.AreEqual(2, definition.CountMarkers(MapMarkerKind.Statue));
        Assert.AreEqual(0, definition.CountMarkers(MapMarkerKind.Waypoint));
        Object.DestroyImmediate(definition);
    }
}
