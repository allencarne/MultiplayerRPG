using UnityEngine;

/// <summary>
/// Every class, in the order the Skill panel shows them as tabs. The server and clients use it to
/// turn a player's class into its ClassDefinition.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/Character/Class Catalog")]
public class ClassCatalog : ScriptableObject
{
    [SerializeField] private ClassDefinition[] classes = new ClassDefinition[0];

    public ClassDefinition[] Classes => classes;

    /// <returns>The definition, or null if the catalog has none for this class.</returns>
    public ClassDefinition Find(PlayerStats.PlayerClass playerClass)
    {
        foreach (ClassDefinition definition in classes)
        {
            if (definition != null && definition.PlayerClass == playerClass) return definition;
        }
        return null;
    }
}
