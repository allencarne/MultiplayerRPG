using System.Collections.Generic;
using UnityEngine;

/// <summary>Every stat definition, in the order the Attribute panel lists them.</summary>
[CreateAssetMenu(menuName = "Scriptable Objects/Stats/Stat Catalog")]
public class StatCatalog : ScriptableObject
{
    [SerializeField] private StatDefinition[] definitions = new StatDefinition[0];

    public IReadOnlyList<StatDefinition> Definitions => definitions;

    /// <returns>The definition for the stat, or null if the catalog has none.</returns>
    public StatDefinition Find(StatType stat)
    {
        foreach (StatDefinition definition in definitions)
        {
            if (definition != null && definition.Stat == stat) return definition;
        }
        return null;
    }
}
