using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time. Draws the Skill panel's pixel-art hexagon frame for single talents as a white PNG with a
/// grey inside, so the node script can tint it by state.
/// Keeps existing files, so hand-drawn replacements survive a second run.
/// </summary>
public class SkillTreeSpriteFactory
{
    public const string Folder = "Assets/Art/UI/SkillTree";
    public const string HexPath = Folder + "/Spr_SkillTree_Hex.png";

    private const int HexSize = 16;
    private readonly Color clear = new Color(1f, 1f, 1f, 0f);
    private readonly Color inside = new Color(0.22f, 0.22f, 0.22f, 1f);

    public Sprite Hex { get; private set; }

    public void CreateOrLoad(System.Text.StringBuilder report)
    {
        EnsureFolder();
        Hex = CreateOrLoad(HexPath, HexSize, 1f, IsInsideHex, report);
    }

    private delegate bool ShapeTest(float x, float y, float radius);

    private Sprite CreateOrLoad(string path, int size, float border, ShapeTest isInside, System.Text.StringBuilder report)
    {
        if (!File.Exists(path))
        {
            File.WriteAllBytes(path, Draw(size, border, isInside).EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            report.AppendLine($"Drew {path}.");
        }
        else report.AppendLine($"Kept {path}.");

        ConfigureImporter(path);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private Texture2D Draw(int size, float border, ShapeTest isInside)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Pixel centres, measured from the middle.
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                bool isShape = isInside(dx, dy, radius);
                bool isInner = isInside(dx, dy, radius - border);
                texture.SetPixel(x, y, !isShape ? clear : isInner ? inside : Color.white);
            }
        }
        texture.Apply();
        return texture;
    }

    // Pointy-top hexagon.
    private bool IsInsideHex(float dx, float dy, float radius)
    {
        float ax = Mathf.Abs(dx);
        float ay = Mathf.Abs(dy);
        float halfWidth = radius * 0.9f;
        return ax <= halfWidth && ay <= radius - ax * 0.5f;
    }

    private void ConfigureImporter(string path)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    private void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(Folder)) return;
        string[] parts = Folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
