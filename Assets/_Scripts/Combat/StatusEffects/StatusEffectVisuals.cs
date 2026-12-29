using System.Collections.Generic;
using UnityEngine;

// Spawns each active effect's Visual Prefab (particles, glow) on the character, on every machine.
public class StatusEffectVisuals : MonoBehaviour
{
    [SerializeField] StatusEffectController controller;
    [SerializeField] Transform visualsParent;

    readonly Dictionary<StatusEffectDefinition, GameObject> instances = new Dictionary<StatusEffectDefinition, GameObject>();
    readonly List<StatusEffectDefinition> endedEffects = new List<StatusEffectDefinition>();

    void OnEnable()
    {
        if (controller == null || visualsParent == null)
        {
            Debug.LogError($"{name}: StatusEffectVisuals is missing a reference.");
            enabled = false;
            return;
        }

        controller.EffectsChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (controller != null) controller.EffectsChanged -= Refresh;
    }

    void Refresh()
    {
        StatusEffectDatabase database = controller.Database;
        if (database == null) return;

        for (int i = 0; i < controller.EffectCount; i++)
        {
            StatusEffectDefinition definition = database.Get(controller.GetEffect(i).DefinitionIndex);
            if (definition == null || definition.VisualPrefab == null || instances.ContainsKey(definition)) continue;

            instances[definition] = Instantiate(definition.VisualPrefab, visualsParent);
        }

        endedEffects.Clear();
        foreach (KeyValuePair<StatusEffectDefinition, GameObject> pair in instances)
        {
            if (controller.GetStacks(pair.Key) == 0) endedEffects.Add(pair.Key);
        }

        foreach (StatusEffectDefinition definition in endedEffects)
        {
            Destroy(instances[definition]);
            instances.Remove(definition);
        }
    }
}
