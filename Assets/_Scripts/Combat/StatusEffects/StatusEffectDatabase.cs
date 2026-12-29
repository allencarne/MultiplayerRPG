using System.Collections.Generic;
using UnityEngine;

// Every status effect in the game. A definition's position in this list is how the network
// refers to it, so server and clients must use the same list: add new effects at the END,
// and don't reorder or remove entries once a version is released. Saves use Id instead.
[CreateAssetMenu(menuName = "Scriptable Objects/Status Effects/Status Effect Database")]
public class StatusEffectDatabase : ScriptableObject
{
    [SerializeField] List<StatusEffectDefinition> definitions = new List<StatusEffectDefinition>();

    Dictionary<StatusEffectDefinition, int> indexByDefinition;

    public int Count => definitions.Count;

    public StatusEffectDefinition Get(int index)
    {
        return index >= 0 && index < definitions.Count ? definitions[index] : null;
    }

    public int IndexOf(StatusEffectDefinition definition)
    {
        if (definition == null) return -1;
        if (indexByDefinition == null) BuildLookup();
        return indexByDefinition.TryGetValue(definition, out int index) ? index : -1;
    }

    void BuildLookup()
    {
        indexByDefinition = new Dictionary<StatusEffectDefinition, int>();
        for (int i = 0; i < definitions.Count; i++)
        {
            if (definitions[i] != null) indexByDefinition[definitions[i]] = i;
        }
    }

    void OnEnable() => indexByDefinition = null;

    // Catches mistakes in the Inspector instead of at runtime.
    void OnValidate()
    {
        indexByDefinition = null;
        var seenIds = new HashSet<string>();

        for (int i = 0; i < definitions.Count; i++)
        {
            StatusEffectDefinition definition = definitions[i];
            if (definition == null)
            {
                Debug.LogWarning($"{name}: entry {i} is empty.", this);
                continue;
            }

            if (string.IsNullOrWhiteSpace(definition.Id))
                Debug.LogWarning($"{name}: {definition.name} has no Id (needed for saves).", definition);
            else if (!seenIds.Add(definition.Id))
                Debug.LogWarning($"{name}: Id \"{definition.Id}\" is used more than once.", definition);
        }
    }
}
