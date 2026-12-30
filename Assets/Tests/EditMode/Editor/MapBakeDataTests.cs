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

    private MapFeature AddSymbolFeature(MapFeatureLook look)
    {
        Object.DestroyImmediate(tilemap.GetComponent<MapFeature>());
        GameObject tree = new GameObject("Tree", typeof(MapFeature));
        SceneManager.MoveGameObjectToScene(tree, scene);
        tree.transform.position = new Vector3(10f, 20f, 0f);
        MapFeature feature = tree.GetComponent<MapFeature>();
        UnityEditor.SerializedObject serialized = new UnityEditor.SerializedObject(feature);
        serialized.FindProperty("drawAs").enumValueIndex = (int)look;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return feature;
    }

    [Test]
    public void Footprint_StandsOnTheSolidColliderAndIsAsWideAsTheArt()
    {
        MapFeature tree = AddSymbolFeature(MapFeatureLook.Tree);
        // The sprite is 1x1 around the root; make the art 3 wide and tall, rising above the trunk.
        SpriteRenderer art = AddSprite(tree.transform, "Leaves");
        art.transform.localScale = new Vector3(3f, 3f, 1f);
        art.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        CircleCollider2D trunk = tree.gameObject.AddComponent<CircleCollider2D>();
        trunk.radius = 0.25f;
        AddSprite(tree.transform, "Shadow").transform.localScale = new Vector3(9f, 9f, 1f);

        Assert.IsTrue(new MapFootprintFinder().TryFind(tree, out MapSymbol symbol));

        Assert.AreEqual(new Vector2(10f, 20f), symbol.Center, "Centred on the trunk, not the leaves above it.");
        Assert.AreEqual(3f, symbol.Size.x, 0.001f, "As wide as the art; the drop shadow doesn't count.");
    }

    [Test]
    public void Footprint_IgnoresTriggersWhenThereIsASolidCollider()
    {
        MapFeature rock = AddSymbolFeature(MapFeatureLook.Rock);
        AddSprite(rock.transform, "Rock");
        BoxCollider2D trigger = rock.gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = new Vector2(5f, 5f);
        rock.gameObject.AddComponent<CircleCollider2D>().radius = 0.5f;

        new MapFootprintFinder().TryFind(rock, out MapSymbol symbol);

        Assert.AreEqual(new Vector2(10f, 20f), symbol.Center);
    }

    [Test]
    public void Scan_DrawsSymbolFeaturesAsSymbolsNotSprites()
    {
        MapFeature tree = AddSymbolFeature(MapFeatureLook.Tree);
        AddSprite(tree.transform, "Leaves");
        MapSceneScanner scanner = new MapSceneScanner();

        MapSceneScan result = scanner.Scan(scene, false);

        Assert.AreEqual(0, result.SpriteCount);
        Assert.AreEqual(1, result.SymbolCount);
        Assert.AreEqual(0, scanner.Renderers.Count);
    }

    [Test]
    public void Painter_PutsATreeOnTheSeaAndMarksItAsLand()
    {
        const int size = 16;
        Color32 sea = new Color32(70, 140, 160, 255);
        Color32[] colors = new Color32[size * size];
        bool[] isSea = new bool[size * size];
        for (int i = 0; i < colors.Length; i++)
        {
            colors[i] = sea;
            isSea[i] = true;
        }
        MapSymbol tree = new MapSymbol { Look = MapFeatureLook.Tree, Center = new Vector2(8f, 8f), Size = new Vector2(8f, 8f) };
        MapStyle style = new MapStyle { TreeColor = new Color(0.3f, 0.5f, 0.25f) };

        new MapSymbolPainter().Paint(colors, isSea, size, size, new Rect(0f, 0f, size, size), 1, new[] { tree }, style);

        int middle = 8 * size + 8;
        Assert.IsFalse(isSea[middle], "The tree's middle counts as land, so the coastline goes around it.");
        Assert.Greater(colors[middle].g, colors[middle].b, "The middle is leafy green, not sea blue.");
        Assert.AreEqual(sea, colors[0], "Pixels away from the tree are untouched.");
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
