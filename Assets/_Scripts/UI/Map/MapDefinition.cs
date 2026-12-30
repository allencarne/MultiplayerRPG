using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One scene's map: the baked picture, the world area it covers and the markers in it. It lives
/// outside the scene, so the map can show areas that aren't loaded and adds nothing to the scene file.
/// </summary>
/// <remarks>
/// The Baked section is written by the map baker (Bake Map on this asset or on the scene's SceneMap).
/// Re-baking overwrites the same picture file, so nothing that references it needs rewiring.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/Map/Map Definition")]
public class MapDefinition : ScriptableObject
{
    // Layers 3 (Obstacle) and 9 (Ground): what the old map camera showed, minus its icon layer.
    private const int DefaultBakeLayers = (1 << 3) | (1 << 9);

    [Header("Area")]
    [Tooltip("The scene this map is baked from.")]
    [SerializeField] private string sceneName;
    [SerializeField] private string displayName = "New Area";
    [SerializeField, Min(1)] private int minLevel = 1;
    [SerializeField, Min(1)] private int maxLevel = 1;

    [Header("Bake settings")]
    [Tooltip("Layers drawn into the map picture. Add Default to include the Foliage and Shadow tilemaps.")]
    [SerializeField] private LayerMask bakeLayers = DefaultBakeLayers;
    [Tooltip("Picture pixels per world unit. The game's sprites are 16; 8 keeps the file small and stays sharp up close.")]
    [SerializeField, Range(2, 16)] private int pixelsPerUnit = 8;
    [Tooltip("World units of sea kept around the land.")]
    [SerializeField, Min(0f)] private float padding = 6f;
    [Tooltip("Fills everything with no tile, such as the sea.")]
    [SerializeField] private Color backgroundColor = new Color(0.29f, 0.565f, 0.643f, 1f);

    [Header("Baked (written by the baker)")]
    [SerializeField] private Texture2D mapTexture;
    [SerializeField] private Rect worldBounds;
    [SerializeField] private List<MapMarkerRecord> markers = new List<MapMarkerRecord>();
    [SerializeField] private string bakedFingerprint;
    [SerializeField] private string bakedOn;

    public string SceneName => sceneName;
    public string DisplayName => displayName;
    public int MinLevel => minLevel;
    public int MaxLevel => maxLevel;
    public LayerMask BakeLayers => bakeLayers;
    public int PixelsPerUnit => pixelsPerUnit;
    public float Padding => padding;
    public Color BackgroundColor => backgroundColor;
    public Texture2D MapTexture => mapTexture;
    public Rect WorldBounds => worldBounds;
    public IReadOnlyList<MapMarkerRecord> Markers => markers;
    public string BakedFingerprint => bakedFingerprint;
    public string BakedOn => bakedOn;
    public bool IsBaked => mapTexture != null && !string.IsNullOrEmpty(bakedFingerprint);

    /// <summary>Where a world position falls on the map picture: (0,0) bottom-left, (1,1) top-right.</summary>
    public Vector2 WorldToNormalized(Vector2 worldPosition)
    {
        if (worldBounds.width <= 0f || worldBounds.height <= 0f) return Vector2.zero;
        return new Vector2(
            (worldPosition.x - worldBounds.xMin) / worldBounds.width,
            (worldPosition.y - worldBounds.yMin) / worldBounds.height);
    }

    public Vector2 NormalizedToWorld(Vector2 normalized) => new Vector2(
        worldBounds.xMin + normalized.x * worldBounds.width,
        worldBounds.yMin + normalized.y * worldBounds.height);

    public int CountMarkers(MapMarkerKind kind)
    {
        int count = 0;
        for (int i = 0; i < markers.Count; i++)
        {
            if (markers[i].Kind == kind) count++;
        }
        return count;
    }

    /// <summary>For a new map made from a scene, so its name is filled in.</summary>
    public void SetScene(string newSceneName, string newDisplayName)
    {
        sceneName = newSceneName;
        displayName = newDisplayName;
    }

    /// <summary>Called by the map baker. Replaces the picture's area, the markers and the fingerprint.</summary>
    public void StoreBake(Texture2D texture, Rect bounds, List<MapMarkerRecord> bakedMarkers, string fingerprint, string bakeTime)
    {
        mapTexture = texture;
        worldBounds = bounds;
        markers = bakedMarkers;
        bakedFingerprint = fingerprint;
        bakedOn = bakeTime;
    }
}
