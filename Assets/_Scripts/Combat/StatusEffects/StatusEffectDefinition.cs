using System.Collections.Generic;
using UnityEngine;

// One asset per status effect (Might, Slow, Stun...). Data only: StatusEffectController runs the rules.
[CreateAssetMenu(menuName = "Scriptable Objects/Status Effects/Status Effect")]
public class StatusEffectDefinition : ScriptableObject
{
    public const int MaxStackLimit = 255; // the synced stack count is a byte

    [Header("Identity")]
    [Tooltip("Stable key for save files, e.g. \"might\". Don't change it once players have saves.")]
    [SerializeField] string id;
    [SerializeField] string displayName;
    [SerializeField] Sprite icon;
    [SerializeField, TextArea] string description;
    [SerializeField] StatusCategory category;

    [Header("Stacking")]
    [SerializeField] StackingRule stacking;
    [Tooltip("Intensity only. Duration and Refresh effects always have one stack.")]
    [SerializeField, Range(1, MaxStackLimit)] int maxStacks = 9;
    [Tooltip("Seconds. No application (and no Duration-stacked total) lasts longer than this.")]
    [SerializeField, Min(0.1f)] float maxDuration = 30f;

    [Header("Stat bonuses (per stack)")]
    [SerializeField] StatusStatModifier[] statModifiers = new StatusStatModifier[0];

    [Header("Over time (every second, per stack)")]
    [SerializeField] StatusPeriodicEffect[] periodicEffects = new StatusPeriodicEffect[0];

    [Header("Control")]
    [Tooltip("What this effect does to the character while it is active.")]
    [SerializeField] StatusControl control;
    [Tooltip("Can't be applied while the target has any of these. Example: Stun is blocked by Immoveable.")]
    [SerializeField] StatusControl blockedBy;
    [Tooltip("Timed stacks end when the character takes damage (Incapacitate).")]
    [SerializeField] bool breaksOnDamage;

    [Header("Visuals")]
    [Tooltip("Optional. Spawned on the character on every machine while the effect is active.")]
    [SerializeField] GameObject visualPrefab;

    public string Id => id;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Icon => icon;
    public string Description => description;
    public StatusCategory Category => category;
    public StackingRule Stacking => stacking;
    public int MaxStacks => maxStacks;
    public float MaxDuration => maxDuration;
    public IReadOnlyList<StatusStatModifier> StatModifiers => statModifiers;
    public IReadOnlyList<StatusPeriodicEffect> PeriodicEffects => periodicEffects;
    public StatusControl Control => control;
    public StatusControl BlockedBy => blockedBy;
    public bool BreaksOnDamage => breaksOnDamage;
    public GameObject VisualPrefab => visualPrefab;

    // The controller credits Bleed damage to whoever applied these effects last.
    public bool DealsDamageOverTime
    {
        get
        {
            foreach (StatusPeriodicEffect effect in periodicEffects)
            {
                if (effect.Resource == PeriodicResource.Damage) return true;
            }
            return false;
        }
    }
}
