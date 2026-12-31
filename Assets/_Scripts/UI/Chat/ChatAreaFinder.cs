using UnityEngine;

/// <summary>
/// Works out which named area a position is in, the same way the minimap does: the map covering the
/// position, then its nearest Area marker, else the map's own name. The server uses it for Say.
/// </summary>
public class ChatAreaFinder
{
    private readonly MapAreaLocator locator = new MapAreaLocator();
    private SceneMap[] maps = new SceneMap[0];

    /// <summary>Finds the loaded maps. Searches the scenes, so call it once per message, then AreaOf for each player.</summary>
    public void Refresh() => maps = Object.FindObjectsByType<SceneMap>();

    /// <returns>The area's name, or empty where no map covers the position.</returns>
    public string AreaOf(Vector2 position)
    {
        foreach (SceneMap map in maps)
        {
            if (map == null || map.Definition == null || !map.Definition.IsBaked || !map.Covers(position)) continue;
            string area = locator.FindArea(map.Markers, position);
            return string.IsNullOrEmpty(area) ? map.Definition.DisplayName : area;
        }
        return string.Empty;
    }
}
