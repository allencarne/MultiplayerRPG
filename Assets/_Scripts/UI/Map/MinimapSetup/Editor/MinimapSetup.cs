using UnityEngine;

/// <summary>
/// One-time setup for the new minimaps. Make one (Create > Scriptable Objects > Map > Minimap Setup),
/// press Build in its Inspector, check both minimaps in Play Mode, then delete this asset and the
/// MinimapSetup folder.
/// </summary>
[CreateAssetMenu(fileName = "Minimap Setup", menuName = "Scriptable Objects/Map/Minimap Setup")]
public class MinimapSetup : ScriptableObject
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private UIThemeSettings themeSettings;
    [SerializeField] private MapIconSet iconSet;
    [Tooltip("Prefabs whose old minimap icon child (MapIcon) gets turned off: the statue and the chest.")]
    [SerializeField] private GameObject[] markedPrefabs = new GameObject[0];
    [Tooltip("For Add Map Extras: the base totem spawner, which gets the event list the maps read.")]
    [SerializeField] private GameObject totemSpawnerPrefab;

    public GameObject PlayerPrefab => playerPrefab;
    public GameObject TotemSpawnerPrefab => totemSpawnerPrefab;
    public UIThemeSettings ThemeSettings => themeSettings;
    public MapIconSet IconSet => iconSet;
    public GameObject[] MarkedPrefabs => markedPrefabs;

    /// <summary>Fills empty fields with the usual assets, where they're found.</summary>
    public void FillBlanks(GameObject foundPlayer, UIThemeSettings foundSettings, MapIconSet foundIcons, GameObject[] foundMarked)
    {
        if (playerPrefab == null) playerPrefab = foundPlayer;
        if (themeSettings == null) themeSettings = foundSettings;
        if (iconSet == null) iconSet = foundIcons;
        if (markedPrefabs == null || markedPrefabs.Length == 0) markedPrefabs = foundMarked;
    }

    public void FillTotemSpawner(GameObject found)
    {
        if (totemSpawnerPrefab == null) totemSpawnerPrefab = found;
    }
}
