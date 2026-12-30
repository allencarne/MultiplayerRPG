using UnityEngine;

/// <summary>
/// Puts this object, with everything under it, into the baked map picture: a tilemap, a tree, a big
/// rock, a building. Anything without one is left off, so small details don't clutter the map.
/// </summary>
/// <remarks>
/// Add it to prefabs (every placed copy follows) and to the tilemaps that make up the land.
/// Tall things look better drawn as a symbol on the ground they stand on (Draw As Tree, Rock or
/// Building) than as their sprites, which lean up the screen. Child sprites named "Shadow" are skipped
/// unless the map's Include Drop Shadows is on. Only affects the bake; it does nothing in the game.
/// </remarks>
[DisallowMultipleComponent]
public class MapFeature : MonoBehaviour
{
    [Tooltip("Sprites draws it as the game does. A symbol is drawn where it stands, as wide as its art.")]
    [SerializeField] private MapFeatureLook drawAs = MapFeatureLook.Sprites;
    [Tooltip("Makes the symbol bigger or smaller than the art's width.")]
    [SerializeField, Range(0.3f, 2f)] private float symbolScale = 1f;

    public MapFeatureLook DrawAs => drawAs;
    public float SymbolScale => symbolScale;
}
