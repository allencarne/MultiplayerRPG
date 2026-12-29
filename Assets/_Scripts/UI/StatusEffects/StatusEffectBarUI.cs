using System.Collections.Generic;
using UnityEngine;

// Shows every visible status effect on one character. Icons are reused, not destroyed,
// and timers count down locally from the synced end time, so nothing is sent per frame.
public class StatusEffectBarUI : MonoBehaviour
{
    [SerializeField] StatusEffectController controller;
    [SerializeField] Transform iconContainer;
    [SerializeField] StatusEffectIconUI iconPrefab;

    readonly List<StatusEffectIconUI> icons = new List<StatusEffectIconUI>();
    int visibleCount;

    void OnEnable()
    {
        if (controller == null || iconContainer == null || iconPrefab == null)
        {
            Debug.LogError($"{name}: StatusEffectBarUI is missing a reference.");
            enabled = false;
            return;
        }

        controller.EffectsChanged += Rebuild;
        Rebuild();
    }

    void OnDisable()
    {
        if (controller != null) controller.EffectsChanged -= Rebuild;
    }

    void Update()
    {
        if (visibleCount == 0) return;

        double now = controller.ServerTimeNow;
        for (int i = 0; i < visibleCount; i++) icons[i].UpdateFill(now);
    }

    void Rebuild()
    {
        StatusEffectDatabase database = controller.Database;
        visibleCount = 0;

        for (int i = 0; database != null && i < controller.EffectCount; i++)
        {
            StatusEffectNetEntry entry = controller.GetEffect(i);
            StatusEffectDefinition definition = database.Get(entry.DefinitionIndex);
            if (definition == null || definition.Category == StatusCategory.Hidden) continue;

            GetIcon(visibleCount).Show(definition, entry);
            visibleCount++;
        }

        for (int i = visibleCount; i < icons.Count; i++) icons[i].gameObject.SetActive(false);
    }

    StatusEffectIconUI GetIcon(int index)
    {
        while (icons.Count <= index) icons.Add(Instantiate(iconPrefab, iconContainer));
        return icons[index];
    }
}
