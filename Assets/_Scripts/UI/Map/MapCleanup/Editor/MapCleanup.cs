using UnityEngine;

/// <summary>
/// One-time clean-up after the new map: removes the old camera minimap's leftovers and the setup tools.
/// Make one (Create > Scriptable Objects > Map > Map Cleanup), press Preview, then Clean Up. Afterwards
/// delete this asset and the MapCleanup folder.
/// </summary>
[CreateAssetMenu(fileName = "Map Cleanup", menuName = "Scriptable Objects/Map/Map Cleanup")]
public class MapCleanup : ScriptableObject
{
    [Tooltip("Its 'Legacy UI (old, disabled)' objects, old Map Camera and old MapIcon are removed.")]
    [SerializeField] private GameObject playerPrefab;
    [Tooltip("Prefabs whose old minimap icon child (MapIcon) is removed.")]
    [SerializeField] private GameObject[] iconPrefabs = new GameObject[0];
    [Tooltip("Moved to the Recycle Bin once the prefabs are clean: old scripts, render textures, unused icons, setup tools.")]
    [SerializeField] private string[] assetsToTrash = new string[0];

    public GameObject PlayerPrefab => playerPrefab;
    public GameObject[] IconPrefabs => iconPrefabs;
    public string[] AssetsToTrash => assetsToTrash;

    public void FillBlanks(GameObject foundPlayer, GameObject[] foundIconPrefabs, string[] defaultAssets)
    {
        if (playerPrefab == null) playerPrefab = foundPlayer;
        if (iconPrefabs == null || iconPrefabs.Length == 0) iconPrefabs = foundIconPrefabs;
        if (assetsToTrash == null || assetsToTrash.Length == 0) assetsToTrash = defaultAssets;
    }
}
