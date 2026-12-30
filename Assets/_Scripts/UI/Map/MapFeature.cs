using UnityEngine;

/// <summary>
/// Puts this object, with everything under it, into the baked map picture: a tilemap, a tree, a big
/// rock, a building. Anything without one is left off, so small details don't clutter the map.
/// </summary>
/// <remarks>
/// Add it to prefabs (every placed copy follows) and to the tilemaps that make up the land.
/// Child sprites named "Shadow" are skipped unless the map's Include Drop Shadows is on.
/// Only affects the bake; it does nothing in the game.
/// </remarks>
[DisallowMultipleComponent]
public class MapFeature : MonoBehaviour
{
}
