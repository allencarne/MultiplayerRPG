using UnityEngine;

/// <summary>
/// One job the Themed Text Migrator runs over every scanned prefab and scene,
/// such as adding ThemedText or baking the theme font.
/// </summary>
public interface IThemedTextPass
{
    string Name { get; }
    string PreviewVerb { get; }
    string ApplyVerb { get; }

    /// <summary>Checks (and when apply is true, changes) the text under root.</summary>
    /// <returns>How many text objects were, or would be, changed.</returns>
    int Process(GameObject root, string path, ThemedTextMigrationReport report, bool apply);
}
