/// <summary>How a map feature appears in the baked picture.</summary>
/// <remarks>Saved by number on prefabs: add new looks at the end only.</remarks>
public enum MapFeatureLook
{
    /// <summary>Its own sprites, as the game draws them. Right for flat things such as tilemaps.</summary>
    Sprites,
    /// <summary>A round leafy canopy on the spot the tree stands.</summary>
    Tree,
    /// <summary>A grey stone on the spot the rock sits.</summary>
    Rock,
    /// <summary>A roof seen from above, the size of the walls.</summary>
    Building,
}
