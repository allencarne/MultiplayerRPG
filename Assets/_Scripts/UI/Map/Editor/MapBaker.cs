using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Bakes a scene's map: renders only the map features (objects with MapFeature), unlit and from
/// straight above, styles the result to look like a map, saves it as a PNG next to the MapDefinition,
/// and records the scene's map markers and a fingerprint of its features.
/// Baking again overwrites the same PNG, so its references never break.
/// </summary>
public class MapBaker
{
    // Large enough for any area we plan; graphics cards may support less, which is checked too.
    private const int MaxPictureSize = 8192;
    private const float CameraDistance = 10f;
    private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    private const string ProgressTitle = "Baking map";
    // Rendered behind the features in a second pass to find the sea exactly; no art uses pure magenta.
    private readonly Color32 seaKey = new Color32(255, 0, 255, 255);
    private readonly MapPictureStyler styler = new MapPictureStyler();
    private readonly MapSymbolPainter symbolPainter = new MapSymbolPainter();

    public MapBakeStatus GetStatus(MapDefinition definition)
    {
        if (string.IsNullOrEmpty(definition.SceneName)) return MapBakeStatus.NoSceneName;
        Scene scene = SceneManager.GetSceneByName(definition.SceneName);
        if (!scene.IsValid() || !scene.isLoaded) return MapBakeStatus.SceneNotOpen;
        if (!definition.IsBaked) return MapBakeStatus.NotBaked;
        MapSceneScan scan = new MapSceneScanner().Scan(scene, definition.IncludesDropShadows);
        return scan.Fingerprint == definition.BakedFingerprint ? MapBakeStatus.UpToDate : MapBakeStatus.OutOfDate;
    }

    /// <returns>False if nothing was baked; the report says why.</returns>
    public bool Bake(MapDefinition definition, StringBuilder report)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            report.AppendLine("FAILED: leave Play Mode first, or the map would include whatever is happening in the game.");
            return false;
        }
        if (!TryGetScene(definition, report, out Scene scene)) return false;

        MapSceneScanner scanner = new MapSceneScanner();
        MapSceneScan scan = scanner.Scan(scene, definition.IncludesDropShadows);
        if (!scan.HasContent)
        {
            report.AppendLine($"FAILED: nothing in '{scene.name}' has a MapFeature component. Add one to the land tilemaps and to prefabs such as trees and buildings.");
            return false;
        }

        Rect bounds = GetPictureBounds(scan.Bounds, definition.Padding);
        int pixelsPerUnit = FitPixelsPerUnit(bounds, definition.PixelsPerUnit, report);
        Vector2Int size = new Vector2Int(Mathf.RoundToInt(bounds.width * pixelsPerUnit), Mathf.RoundToInt(bounds.height * pixelsPerUnit));
        string path = GetPicturePath(definition);
        try
        {
            EditorUtility.DisplayProgressBar(ProgressTitle, "Rendering the map features", 0.2f);
            byte[] png = RenderPicture(definition, scanner, bounds, size, pixelsPerUnit, report);
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, path), png);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        Texture2D picture = ImportPicture(path, size);

        List<MapMarkerRecord> markers = CollectMarkers(scene, report);
        definition.StoreBake(picture, bounds, markers, scan.Fingerprint, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssets();

        report.AppendLine($"Baked {definition.name} from '{scene.name}': {size.x}x{size.y} px at {pixelsPerUnit} px per unit.");
        report.AppendLine($"Covers x {bounds.xMin}..{bounds.xMax}, y {bounds.yMin}..{bounds.yMax} " +
            $"({scan.TilemapCount} tilemaps, {scan.TileCount} tiles, {scan.SpriteCount} sprites, {scan.SymbolCount} symbols).");
        report.AppendLine($"Picture: {path}");
        ReportMarkerCounts(markers, report);
        return true;
    }

    private bool TryGetScene(MapDefinition definition, StringBuilder report, out Scene scene)
    {
        scene = default;
        if (string.IsNullOrEmpty(definition.SceneName))
        {
            report.AppendLine($"FAILED: set Scene Name on {definition.name} first.");
            return false;
        }
        scene = SceneManager.GetSceneByName(definition.SceneName);
        if (scene.IsValid() && scene.isLoaded) return true;
        report.AppendLine($"FAILED: open the '{definition.SceneName}' scene first; the map is baked from it.");
        return false;
    }

    // Whole world units, so every unit is the same number of pixels and pixel art stays crisp.
    private Rect GetPictureBounds(Rect content, float padding) => Rect.MinMaxRect(
        Mathf.Floor(content.xMin - padding), Mathf.Floor(content.yMin - padding),
        Mathf.Ceil(content.xMax + padding), Mathf.Ceil(content.yMax + padding));

    private int FitPixelsPerUnit(Rect bounds, int wanted, StringBuilder report)
    {
        int limit = Mathf.Min(MaxPictureSize, SystemInfo.maxTextureSize);
        int fitting = Mathf.FloorToInt(limit / Mathf.Max(bounds.width, bounds.height));
        if (wanted <= fitting) return wanted;
        report.AppendLine($"NOTE: the area is too big for {wanted} px per unit; used {fitting} so the picture stays within {limit} px.");
        return Mathf.Max(1, fitting);
    }

    private string GetPicturePath(MapDefinition definition)
    {
        string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(definition)).Replace('\\', '/');
        return $"{folder}/{definition.name}_Picture.png";
    }

    // Two renders of the same features: one over the sea colour for the picture, one over a key colour
    // to tell sea from land exactly, which the coastline and shallows need. Symbols go on top, then the style.
    private byte[] RenderPicture(MapDefinition definition, MapSceneScanner scanner, Rect bounds, Vector2Int size, int pixelsPerUnit, StringBuilder report)
    {
        Material unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
        if (unlit == null) report.AppendLine($"NOTE: couldn't find {UnlitMaterialPath}, so the map keeps the scene's lighting.");
        Color32[] colors;
        bool[] isSea;
        using (MapBakeStage stage = new MapBakeStage(scanner.Renderers, unlit))
        {
            colors = Render(bounds, size, definition.BackgroundColor, stage.FeatureLayers);
            isSea = FindSea(Render(bounds, size, seaKey, stage.FeatureLayers));
        }
        symbolPainter.Paint(colors, isSea, size.x, size.y, bounds, pixelsPerUnit, scanner.Symbols, definition.Style);
        if (definition.Style.Enabled)
        {
            EditorUtility.DisplayProgressBar(ProgressTitle, "Styling the picture", 0.6f);
            styler.Apply(colors, isSea, size.x, size.y, definition.Style, pixelsPerUnit);
        }
        return Encode(colors, size);
    }

    private bool[] FindSea(Color32[] keyed)
    {
        bool[] isSea = new bool[keyed.Length];
        for (int i = 0; i < keyed.Length; i++)
        {
            Color32 c = keyed[i];
            isSea[i] = c.r == seaKey.r && c.g == seaKey.g && c.b == seaKey.b;
        }
        return isSea;
    }

    private byte[] Encode(Color32[] colors, Vector2Int size)
    {
        Texture2D picture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        try
        {
            picture.SetPixels32(colors);
            return picture.EncodeToPNG();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(picture);
        }
    }

    private Color32[] Render(Rect bounds, Vector2Int size, Color background, int cullingMask)
    {
        GameObject holder = new GameObject("Map Bake Camera") { hideFlags = HideFlags.HideAndDontSave };
        RenderTexture target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Texture2D readback = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        RenderTexture previousActive = RenderTexture.active;
        try
        {
            Camera camera = SetUpCamera(holder, bounds, target, background, cullingMask);
            RenderOnce(camera, target);
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            readback.Apply();
            return readback.GetPixels32();
        }
        finally
        {
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(readback);
            UnityEngine.Object.DestroyImmediate(holder);
        }
    }

    private Camera SetUpCamera(GameObject holder, Rect bounds, RenderTexture target, Color background, int cullingMask)
    {
        holder.transform.position = new Vector3(bounds.center.x, bounds.center.y, -CameraDistance);
        Camera camera = holder.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = bounds.height * 0.5f;
        camera.aspect = bounds.width / bounds.height;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = background;
        camera.cullingMask = cullingMask;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = CameraDistance * 4f;
        camera.targetTexture = target;
        return camera;
    }

    // URP renders a lone camera through a render request; Camera.Render is the fallback for other pipelines.
    private void RenderOnce(Camera camera, RenderTexture target)
    {
        RenderPipeline.StandardRequest request = new RenderPipeline.StandardRequest();
        if (RenderPipeline.SupportsRenderRequest(camera, request))
        {
            request.destination = target;
            RenderPipeline.SubmitRenderRequest(camera, request);
            return;
        }
        camera.Render();
    }

    // Settings are applied the first time only, so changes made by hand in the importer survive a re-bake.
    private Texture2D ImportPicture(string path, Vector2Int size)
    {
        bool isNew = AssetImporter.GetAtPath(path) == null;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (isNew)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
        // Always: a smaller max size or power-of-two scaling would blur or stretch the map.
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, Mathf.NextPowerOfTwo(Mathf.Max(size.x, size.y)));
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private List<MapMarkerRecord> CollectMarkers(Scene scene, StringBuilder report)
    {
        List<MapMarkerRecord> records = new List<MapMarkerRecord>();
        HashSet<string> ids = new HashSet<string>();
        int renamed = 0;
        // Hierarchy order, so the same copy keeps the shared Id every bake.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MapMarker marker in root.GetComponentsInChildren<MapMarker>(false))
            {
                if (string.IsNullOrEmpty(marker.Id) || !ids.Add(marker.Id))
                {
                    GiveNewId(marker);
                    ids.Add(marker.Id);
                    renamed++;
                }
                records.Add(marker.ToRecord());
            }
        }
        new NPCMarkerCollector().Collect(scene, records, null, false);
        if (renamed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            report.AppendLine($"Gave {renamed} map markers their own Id (prefab copies share one until then). SAVE THE SCENE so the game uses the same Ids.");
        }
        records.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : string.CompareOrdinal(a.DisplayName, b.DisplayName));
        return records;
    }

    // Recorded as a prefab override, so each placed statue or chest keeps its own Id.
    private void GiveNewId(MapMarker marker)
    {
        Undo.RecordObject(marker, "Give map marker a new Id");
        marker.AssignNewId();
        PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
    }

    private void ReportMarkerCounts(List<MapMarkerRecord> markers, StringBuilder report)
    {
        if (markers.Count == 0)
        {
            report.AppendLine("No map markers in the scene yet. Add MapMarker to statues, landmarks and so on (NPC vendors are found from the NPC spawners).");
            return;
        }
        StringBuilder counts = new StringBuilder();
        foreach (MapMarkerKind kind in Enum.GetValues(typeof(MapMarkerKind)))
        {
            int count = 0;
            foreach (MapMarkerRecord marker in markers) if (marker.Kind == kind) count++;
            if (count > 0) counts.Append(counts.Length > 0 ? ", " : "").Append($"{count} {kind}");
        }
        report.AppendLine($"Markers: {counts}.");
    }
}
