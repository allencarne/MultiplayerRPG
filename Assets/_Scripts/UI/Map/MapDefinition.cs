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
    [Header("Area")]
    [Tooltip("The scene this map is baked from.")]
    [SerializeField] private string sceneName;
    [SerializeField] private string displayName = "New Area";
    [SerializeField, Min(1)] private int minLevel = 1;
    [SerializeField, Min(1)] private int maxLevel = 1;

    [Header("Bake settings")]
    [Tooltip("Only objects with a MapFeature component are drawn. This also draws their child sprites named Shadow.")]
    [SerializeField] private bool includesDropShadows;
    [Tooltip("Picture pixels per world unit. The game's sprites are 16; 8 keeps the file small and stays sharp up close.")]
    [SerializeField, Range(2, 16)] private int pixelsPerUnit = 8;
    [Tooltip("World units of sea kept around the land.")]
    [SerializeField, Min(0f)] private float padding = 6f;
    [Tooltip("The sea: fills everything with no map feature.")]
    [SerializeField] private Color backgroundColor = new Color(0.29f, 0.565f, 0.643f, 1f);
    [SerializeField] private MapStyle style = new MapStyle
    {
        Enabled = true,
        Saturation = 0.8f,
        PaperTint = new Color(0.96f, 0.89f, 0.72f),
        PaperTintAmount = 0.16f,
        Coastline = new Color(0.22f, 0.17f, 0.12f, 0.85f),
        CoastlineWidth = 1,
        ShallowWater = new Color(0.56f, 0.79f, 0.80f),
        ShallowWidth = 2f,
        WaveLine = true,
        TreeColor = new Color(0.30f, 0.50f, 0.25f),
        RockColor = new Color(0.60f, 0.57f, 0.52f),
        RoofColor = new Color(0.66f, 0.40f, 0.27f),
        SymbolShadow = 0.3f,
        // Flat by default: grain and dark edges read as noise, and dark edges would show where the picture ends.
        Grain = 0f,
        EdgeDarkening = 0f,
    };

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
    public bool IncludesDropShadows => includesDropShadows;
    public int PixelsPerUnit => pixelsPerUnit;
    public float Padding => padding;
    public Color BackgroundColor => backgroundColor;
    public MapStyle Style => style;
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
