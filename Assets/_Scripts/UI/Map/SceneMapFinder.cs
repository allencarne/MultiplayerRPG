using UnityEngine;

/// <summary>
/// Finds the map for where the player stands among the loaded scenes. Searches the scenes, so call it
/// when something changes (opening a map, a scene loading), never every frame.
/// </summary>
public class SceneMapFinder
{
    /// <returns>The baked map covering the position, else any baked map, else null.</returns>
    public SceneMap Find(Vector2 position, bool hasPosition)
    {
        SceneMap fallback = null;
        foreach (SceneMap sceneMap in Object.FindObjectsByType<SceneMap>())
        {
            if (sceneMap.Definition == null || !sceneMap.Definition.IsBaked) continue;
            if (hasPosition && sceneMap.Covers(position)) return sceneMap;
            if (fallback == null) fallback = sceneMap;
        }
        return fallback;
    }
}
