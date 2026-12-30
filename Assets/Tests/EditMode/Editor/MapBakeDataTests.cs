using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class MapBakeDataTests
{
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
        GameObject map = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer), typeof(MapFeature));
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

    private MapSceneScan Scan(bool includesDropShadows = false) => new MapSceneScanner().Scan(scene, includesDropShadows);

    private SpriteRenderer AddSprite(Transform parent, string objectName)
    {
        GameObject child = new GameObject(objectName, typeof(SpriteRenderer));
        child.transform.SetParent(parent, false);
        SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f, 4f);
        return renderer;
    }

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
    public void Scan_IgnoresTilemapsWithoutAMapFeature()
    {
        tilemap.SetTile(new Vector3Int(0, 0, 0), sand);
        Object.DestroyImmediate(tilemap.GetComponent<MapFeature>());
        Assert.IsFalse(Scan().HasContent);
    }

    [Test]
    public void Scan_SkipsDropShadowsUnlessAsked()
    {
        Object.DestroyImmediate(tilemap.GetComponent<MapFeature>());
        GameObject tree = new GameObject("Tree", typeof(MapFeature));
        SceneManager.MoveGameObjectToScene(tree, scene);
        AddSprite(tree.transform, "Trunk");
        AddSprite(tree.transform, "Shadow");

        Assert.AreEqual(1, Scan().SpriteCount);
        Assert.AreEqual(2, Scan(true).SpriteCount);
    }

    [Test]
    public void Scan_CountsANestedFeatureOnce()
    {
        Object.DestroyImmediate(tilemap.GetComponent<MapFeature>());
        GameObject hut = new GameObject("Hut", typeof(MapFeature));
        SceneManager.MoveGameObjectToScene(hut, scene);
        SpriteRenderer table = AddSprite(hut.transform, "Table");
        table.gameObject.AddComponent<MapFeature>();

        Assert.AreEqual(1, Scan().SpriteCount);
    }

    [Test]
    public void Styler_InksTheShoreAndLeavesOpenSeaAlone()
    {
        // A 9x1 strip: land on the left, sea to the right.
        const int width = 9;
        Color32 sea = new Color32(70, 140, 160, 255);
        Color32[] colors = new Color32[width];
        bool[] isSea = new bool[width];
        for (int x = 0; x < width; x++)
        {
            isSea[x] = x > 0;
            colors[x] = isSea[x] ? sea : new Color32(200, 180, 120, 255);
        }
        MapStyle style = new MapStyle { Enabled = true, Saturation = 1f, Coastline = Color.black, CoastlineWidth = 1 };

        new MapPictureStyler().Apply(colors, isSea, width, 1, style, 8);

        Assert.AreEqual(new Color32(0, 0, 0, 255), colors[1], "The sea pixel touching land is inked.");
        Assert.AreEqual(sea, colors[width - 1], "Open sea keeps its colour when grain, tint and edges are off.");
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
