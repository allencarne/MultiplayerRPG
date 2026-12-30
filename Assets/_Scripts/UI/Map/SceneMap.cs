using UnityEngine;

/// <summary>
/// Says which MapDefinition belongs to this scene. Put one in every scene that has a map.
/// In the Editor it also warns on Play when the scene's tiles have changed since the map was baked.
/// </summary>
public class SceneMap : MonoBehaviour
{
    [SerializeField] private MapDefinition definition;

    public MapDefinition Definition => definition;

    private void Awake()
    {
        if (definition == null)
        {
            Debug.LogWarning($"{name}: SceneMap has no MapDefinition; this scene won't have a map.", this);
            return;
        }
#if UNITY_EDITOR
        WarnIfOutOfDate();
#endif
    }

#if UNITY_EDITOR
    // Editor only: scanning every tile costs a few milliseconds, which builds never need to pay.
    private void WarnIfOutOfDate()
    {
        if (!definition.IsBaked)
        {
            Debug.LogWarning($"{name}: the map '{definition.name}' has never been baked. Select this object and press Bake Map.", this);
            return;
        }
        MapSceneScan scan = new MapSceneScanner().Scan(gameObject.scene, definition.IncludesDropShadows);
        if (scan.Fingerprint == definition.BakedFingerprint) return;
        Debug.LogWarning($"{name}: the map '{definition.name}' is out of date: this scene's map features changed since " +
            $"it was baked ({definition.BakedOn}). Select this object and press Bake Map.", this);
    }
#endif
}
