using System;
using System.Collections.Generic;
using UnityEngine;

// Shows every visible status effect on one character. Icons are reused, not destroyed,
// and timers count down locally from the synced end time, so nothing is sent per frame.
public class StatusEffectBarUI : MonoBehaviour
{
    [SerializeField] StatusEffectController controller;
    [SerializeField] Transform iconContainer;
    [SerializeField] StatusEffectIconUI iconPrefab;

    [Header("Shown in this bar")]
    [SerializeField] bool showBuffs = true;
    [SerializeField] bool showDebuffs = true;
    [SerializeField] bool showCrowdControl = true;

    readonly List<StatusEffectIconUI> icons = new List<StatusEffectIconUI>();
    int visibleCount;

    public bool HasIcons => visibleCount > 0;

    // Raised only when the bar goes from empty to showing icons, or back (NameplateLift listens).
    public event Action<bool> HasIconsChanged;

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
        bool hadIcons = HasIcons;
        StatusEffectDatabase database = controller.Database;
        visibleCount = 0;

        for (int i = 0; database != null && i < controller.EffectCount; i++)
        {
            StatusEffectNetEntry entry = controller.GetEffect(i);
            StatusEffectDefinition definition = database.Get(entry.DefinitionIndex);
            if (definition == null || !IsShown(definition.Category)) continue;

            GetIcon(visibleCount).Show(definition, entry);
            visibleCount++;
        }

        for (int i = visibleCount; i < icons.Count; i++) icons[i].gameObject.SetActive(false);

        if (hadIcons != HasIcons) HasIconsChanged?.Invoke(HasIcons);
    }

    bool IsShown(StatusCategory category)
    {
        switch (category)
        {
            case StatusCategory.Buff: return showBuffs;
            case StatusCategory.Debuff: return showDebuffs;
            case StatusCategory.CrowdControl: return showCrowdControl;
            default: return false; // Hidden
        }
    }

    StatusEffectIconUI GetIcon(int index)
    {
        while (icons.Count <= index) icons.Add(Instantiate(iconPrefab, iconContainer));
        return icons[index];
    }
}
