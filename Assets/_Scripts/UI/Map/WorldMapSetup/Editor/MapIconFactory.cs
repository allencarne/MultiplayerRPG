using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws the map's starter icons (12x12 pixel art, written as text grids below) and makes the
/// MapIconSet that uses them. Existing PNGs are never overwritten, so repainted icons are safe.
/// </summary>
public class MapIconFactory
{
    public const string IconFolder = "Assets/Art/UI/Map";
    public const string IconSetPath = "Assets/ScriptableObjects/Maps/SO_MapIcons.asset";

    private readonly Dictionary<char, Color32> palette = new Dictionary<char, Color32>
    {
        { 'k', new Color32(42, 31, 23, 255) },    // outline
        { 'G', new Color32(205, 199, 186, 255) }, // stone, lit
        { 'g', new Color32(150, 144, 134, 255) }, // stone
        { 'd', new Color32(98, 92, 84, 255) },    // stone, shaded
        { 'Y', new Color32(255, 232, 150, 255) }, // gold, lit
        { 'y', new Color32(255, 194, 71, 255) },  // gold
        { 'o', new Color32(214, 128, 46, 255) },  // gold, shaded
        { 'O', new Color32(255, 160, 90, 255) },  // ember, lit
        { 'r', new Color32(214, 70, 56, 255) },   // ember
        { 'B', new Color32(186, 128, 74, 255) },  // wood, lit
        { 'b', new Color32(132, 84, 48, 255) },   // wood
        { 'n', new Color32(30, 36, 48, 255) },    // deep shadow
        { 'C', new Color32(214, 250, 255, 255) }, // crystal, lit
        { 'c', new Color32(96, 200, 222, 255) },  // crystal
        { 'w', new Color32(255, 255, 255, 255) },
    };

    private readonly string[] statue =
    {
        "....kkkk....",
        "...kGGgdk...",
        "...kGggdk...",
        "...kGggdk...",
        "...kGggdk...",
        "...kGggdk...",
        "...kGggdk...",
        "..kkGggdkk..",
        "..kGGggddk..",
        ".kkkkkkkkkk.",
        ".kGGgggggdk.",
        ".kkkkkkkkkk.",
    };

    private readonly string[] chest =
    {
        "............",
        "............",
        "..kkkkkkkk..",
        ".kBBBBBBBBk.",
        ".kBbbbbbbBk.",
        ".kkkkyykkkk.",
        ".kbbbyYbbbk.",
        ".kbbbkkbbbk.",
        ".kbbbbbbbbk.",
        ".kbbbbbbbbk.",
        ".kkkkkkkkkk.",
        "............",
    };

    private readonly string[] chestOpen =
    {
        "..kkkkkkkk..",
        ".kBBBBBBBBk.",
        ".kBbbbbbbBk.",
        ".kkkkkkkkkk.",
        ".knnnnnnnnk.",
        ".kkkkkkkkkk.",
        ".kbbbbbbbbk.",
        ".kbbbbbbbbk.",
        ".kbbbbbbbbk.",
        ".kbbbbbbbbk.",
        ".kkkkkkkkkk.",
        "............",
    };

    private readonly string[] waypoint =
    {
        ".....kk.....",
        "....kCck....",
        "...kCCcck...",
        "..kCCcccck..",
        ".kCCcccccnk.",
        "kCCcccccccnk",
        ".kcccccccnk.",
        "..kcccccnk..",
        "...kcccnk...",
        "....kcnk....",
        ".....kk.....",
        "............",
    };

    private readonly string[] dot =
    {
        "............",
        "............",
        "....kkkk....",
        "...kYYyyk...",
        "..kYYyyyok..",
        "..kYyyyyok..",
        "..kyyyyook..",
        "...kyyook...",
        "....kkkk....",
        "............",
        "............",
        "............",
    };

    private readonly string[] vendor =
    {
        "............",
        "....kkkk....",
        ".....kk.....",
        "....kBBk....",
        "...kBbbbk...",
        "..kBbyybbk..",
        "..kbbyybbk..",
        "..kbbbbbbk..",
        "..kbbbbbbk..",
        "...kkkkkk...",
        "............",
        "............",
    };

    private readonly string[] quest =
    {
        "....kkkk....",
        "....kYyk....",
        "....kYyk....",
        "....kYyk....",
        "....kYyk....",
        "....kyok....",
        "....kyok....",
        "....kkkk....",
        "............",
        "....kkkk....",
        "....kyok....",
        "....kkkk....",
    };

    private readonly string[] player =
    {
        "............",
        "............",
        "....kkkk....",
        "...kwwYyk...",
        "..kwwYyyok..",
        "..kwYyyyok..",
        "..kYyyyyok..",
        "..kyyyyook..",
        "...kyyook...",
        "....kkkk....",
        "............",
        "............",
    };

    private readonly string[] ring =
    {
        "....wwww....",
        "..ww....ww..",
        ".w........w.",
        ".w........w.",
        "w..........w",
        "w..........w",
        "w..........w",
        "w..........w",
        ".w........w.",
        ".w........w.",
        "..ww....ww..",
        "....wwww....",
    };

    public Sprite Ring { get; private set; }
    public Sprite QuestIcon { get; private set; }

    /// <summary>The existing icon set, or a new one with freshly drawn icons.</summary>
    public MapIconSet LoadOrCreateIconSet(List<string> report)
    {
        Sprite statueIcon = Draw("Statue", statue, null);
        Sprite statueDone = Draw("Statue_Done", statue, new Dictionary<char, char> { { 'G', 'Y' }, { 'g', 'y' }, { 'd', 'o' } });
        Sprite chestIcon = Draw("Chest", chest, null);
        Sprite chestDone = Draw("Chest_Open", chestOpen, null);
        Sprite waypointIcon = Draw("Waypoint", waypoint, null);
        Sprite landmarkIcon = Draw("Landmark", dot, null);
        Sprite eventIcon = Draw("Event", dot, new Dictionary<char, char> { { 'Y', 'O' }, { 'y', 'r' }, { 'o', 'b' } });
        Sprite vendorIcon = Draw("Vendor", vendor, null);
        QuestIcon = Draw("Quest", quest, null);
        Sprite playerIcon = Draw("Player", player, null);
        Ring = Draw("Player_Ring", ring, null);

        MapIconSet existing = AssetDatabase.LoadAssetAtPath<MapIconSet>(IconSetPath);
        if (existing != null)
        {
            report.Add($"Kept the existing icon set {IconSetPath}.");
            return existing;
        }
        MapIconSet set = ScriptableObject.CreateInstance<MapIconSet>();
        set.SetUp(new List<MapIconEntry>
        {
            new MapIconEntry(MapMarkerKind.Area, null, null, "Area", "", "", true, new Vector2(0f, 6f), ""),
            new MapIconEntry(MapMarkerKind.Landmark, landmarkIcon, null, "Landmark", "", "", true, new Vector2(3.5f, 0f), ""),
            new MapIconEntry(MapMarkerKind.Waypoint, waypointIcon, null, "Waypoint", "", "", false, Vector2.zero, ""),
            new MapIconEntry(MapMarkerKind.Statue, statueIcon, statueDone, "Praying Statue", "Prayed here", "Not yet prayed at", false, Vector2.zero, "Statues"),
            new MapIconEntry(MapMarkerKind.Chest, chestIcon, chestDone, "Loot Chest", "Opened", "Not yet opened", false, new Vector2(2.2f, 0f), "Chests"),
            new MapIconEntry(MapMarkerKind.QuestGiver, QuestIcon, null, "Quest", "", "", false, new Vector2(2.6f, 0f), ""),
            new MapIconEntry(MapMarkerKind.Vendor, vendorIcon, null, "Merchant", "", "", false, new Vector2(3f, 0f), ""),
            new MapIconEntry(MapMarkerKind.Event, eventIcon, null, "Event", "", "", false, Vector2.zero, ""),
        }, playerIcon);
        Directory.CreateDirectory(Path.GetDirectoryName(IconSetPath));
        AssetDatabase.CreateAsset(set, IconSetPath);
        report.Add($"Made the icon set {IconSetPath} with starter icons in {IconFolder}.");
        return set;
    }

    private Sprite Draw(string iconName, string[] rows, Dictionary<char, char> remap)
    {
        string path = $"{IconFolder}/Spr_UI_Map_{iconName}.png";
        string fullPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
        if (!File.Exists(fullPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, Paint(rows, remap));
            AssetDatabase.ImportAsset(path);
            SetImportSettings(path);
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Rows are written top first; textures store the bottom row first.
    private byte[] Paint(string[] rows, Dictionary<char, char> remap)
    {
        int size = rows.Length;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        try
        {
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                string row = rows[size - 1 - y];
                for (int x = 0; x < size; x++)
                {
                    char key = x < row.Length ? row[x] : '.';
                    if (remap != null && remap.TryGetValue(key, out char swapped)) key = swapped;
                    pixels[y * size + x] = palette.TryGetValue(key, out Color32 color) ? color : new Color32(0, 0, 0, 0);
                }
            }
            texture.SetPixels32(pixels);
            return texture.EncodeToPNG();
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }

    private void SetImportSettings(string path)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }
}
