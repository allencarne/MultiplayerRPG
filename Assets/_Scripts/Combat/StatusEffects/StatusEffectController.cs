using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One per character. The server runs the rules (StatusEffectCollection), turns stacks into
// stat modifiers on CharacterStats (already synced since step 1c), and syncs a small summary
// of active effects that every client uses for icons and visuals.
public class StatusEffectController : NetworkBehaviour
{
    [SerializeField] StatusEffectDatabase database;
    [SerializeField] CharacterStats stats;

    // Server-written. NetworkLists must be created at declaration, not in OnNetworkSpawn.
    readonly NetworkList<StatusEffectNetEntry> netEffects = new NetworkList<StatusEffectNetEntry>();

    // Server only.
    readonly StatusEffectCollection collection = new StatusEffectCollection();
    readonly Dictionary<StatusEffectDefinition, StatModifier[]> appliedModifiers = new Dictionary<StatusEffectDefinition, StatModifier[]>();
    int lastLinkKey; // server only

    // Server only: over-time effects all tick together once a second.
    const double TickInterval = 1d;
    readonly float[] tickAmounts = new float[Enum.GetValues(typeof(PeriodicResource)).Length];
    readonly ResourceTicker healthTicker = new ResourceTicker();
    readonly ResourceTicker manaTicker = new ResourceTicker();
    readonly ResourceTicker enduranceTicker = new ResourceTicker();
    readonly ResourceTicker damageTicker = new ResourceTicker();
    ulong lastDamageApplierId; // server only: credited for Bleed damage (kill XP, enemy aggro)
    double nextTickTime;

    // Every machine: the combined control flags of all active effects, rebuilt from the synced list.
    readonly StatusControlState control = new StatusControlState();

    // Raised on every machine whenever the synced list changes (UI and visuals listen).
    public event Action EffectsChanged;

    // Raised on every machine when the control flags change: old flags first, then new flags.
    public event Action<StatusControl, StatusControl> ControlChanged;

    public StatusControl ControlFlags => control.Flags;
    public bool HasControl => control.HasControl;
    public bool CanMove => control.CanMove;
    public bool CanCast => control.CanCast;
    public bool CanAttack => control.CanAttack;
    public bool Has(StatusControl flags) => control.Has(flags);

    public StatusEffectDatabase Database => database;
    public int EffectCount => netEffects.Count;
    public StatusEffectNetEntry GetEffect(int index) => netEffects[index];
    public double ServerTimeNow => NetworkManager != null ? NetworkManager.ServerTime.Time : 0d;

    void Awake()
    {
        if (stats == null) stats = GetComponent<CharacterStats>();
        if (stats == null) Debug.LogError($"{name}: StatusEffectController needs a CharacterStats.");
        if (database == null) Debug.LogError($"{name}: StatusEffectController has no Status Effect Database assigned.");
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        netEffects.OnListChanged += HandleNetEffectsChanged;

        if (IsServer)
        {
            collection.EffectChanged += HandleEffectChanged;
            if (stats != null)
            {
                stats.OnDeath.AddListener(RemoveTimedStacks);
                stats.OnDamaged.AddListener(HandleDamaged);
            }
            SyncEffectsAddedBeforeSpawn();
        }

        // Late joiners: the list already holds everything active, but its first sync raises no
        // OnListChanged. Build the flags and UI now; no ControlChanged, nothing new happened.
        RecalculateControl(false);
        EffectsChanged?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        netEffects.OnListChanged -= HandleNetEffectsChanged;

        if (IsServer)
        {
            collection.EffectChanged -= HandleEffectChanged;
            if (stats != null)
            {
                stats.OnDeath.RemoveListener(RemoveTimedStacks);
                stats.OnDamaged.RemoveListener(HandleDamaged);
            }
        }

        base.OnNetworkDespawn();
    }

    void Update()
    {
        if (!IsServer) return;

        double now = ServerTimeNow;
        collection.RemoveExpired(now); // returns immediately unless a stack is due

        if (now < nextTickTime) return;
        nextTickTime = now + TickInterval;
        TickPeriodicEffects();
    }

    #region Queries (every machine)

    public int GetStacks(StatusEffectDefinition definition)
    {
        if (database == null) return 0;
        int definitionIndex = database.IndexOf(definition);
        if (definitionIndex < 0) return 0;

        int listIndex = FindNetIndex((ushort)definitionIndex);
        return listIndex >= 0 ? netEffects[listIndex].Stacks : 0;
    }

    #endregion

    #region Applying and removing (server)

    // Returns false when nothing was applied: blocked (Immoveable), dead, or bad input.
    public bool ApplyTimed(StatusEffectDefinition definition, int stacks, float duration, NetworkObject applier)
    {
        if (!IsServer)
        {
            Debug.LogError($"{name}: ApplyTimed must run on the server. Ignored {(definition != null ? definition.name : "null")}.");
            return false;
        }

        if (!CanApply(definition, stacks, duration)) return false;

        ulong applierId = applier != null ? applier.NetworkObjectId : 0;
        if (definition.DealsDamageOverTime) lastDamageApplierId = applierId;
        collection.ApplyTimed(definition, stacks, duration, ServerTimeNow, applierId);
        return true;
    }

    public void Remove(StatusEffectDefinition definition)
    {
        if (!IsServer) return;
        collection.Remove(definition);
    }

    public void RemoveAll()
    {
        if (!IsServer) return;
        collection.RemoveAll();
    }

    // Each source of linked stacks gets its own key, so two sources granting the same
    // effect never overwrite each other.
    public int CreateLinkKey() => ++lastLinkKey;

    public void SetLinkedStacks(StatusEffectDefinition definition, int linkKey, int stacks)
    {
        if (!IsServer)
        {
            Debug.LogError($"{name}: SetLinkedStacks must run on the server.");
            return;
        }

        if (definition == null || database == null || database.IndexOf(definition) < 0)
        {
            Debug.LogError($"{name}: {(definition != null ? definition.name : "null")} isn't in the Status Effect Database.");
            return;
        }

        collection.SetLinkedStacks(definition, linkKey, Mathf.Clamp(stacks, 0, StatusEffectDefinition.MaxStackLimit));
    }

    // Death clears timed stacks. Linked stacks belong to their source, which removes them itself.
    public void RemoveTimedStacks()
    {
        if (!IsServer) return;
        collection.RemoveAllTimed();
    }

    // Incapacitate and anything else marked Breaks On Damage ends on the first real hit.
    void HandleDamaged(float amount)
    {
        if (amount <= 0f) return;
        collection.RemoveTimedBrokenByDamage();
    }

    bool CanApply(StatusEffectDefinition definition, int stacks, float duration)
    {
        if (definition == null)
        {
            Debug.LogWarning($"{name}: ApplyTimed was called with no definition.");
            return false;
        }

        if (database == null || database.IndexOf(definition) < 0)
        {
            Debug.LogError($"{name}: {definition.name} isn't in the Status Effect Database, so it can't be synced. Add it to the database asset.");
            return false;
        }

        if (stacks < 1 || !float.IsFinite(duration) || duration <= 0f)
        {
            Debug.LogWarning($"{name}: ignored {definition.name} with {stacks} stacks for {duration}s.");
            return false;
        }

        // Designed behaviour, not an error: a Stun on an Immoveable character simply does nothing.
        if (control.IsBlocked(definition)) return false;

        return stats == null || !stats.isDead;
    }

    #endregion

    #region Owner requests (until skills run on the server, roadmap step 4)

    // Player Cast/Action/Recovery effects run on the owner's machine, so a self-buff from
    // those phases comes through here. The server only accepts Buff-category effects on the
    // sender's own character, capped by the definition: never debuffs or crowd control.
    public void RequestApplyFromOwner(StatusEffectDefinition definition, int stacks, float duration)
    {
        if (IsServer)
        {
            ApplyTimed(definition, stacks, duration, NetworkObject);
            return;
        }

        if (!IsOwner)
        {
            Debug.LogWarning($"{name}: a client can only request status effects on its own character until skills run on the server.");
            return;
        }

        int definitionIndex = database != null ? database.IndexOf(definition) : -1;
        if (definitionIndex < 0)
        {
            Debug.LogError($"{name}: {(definition != null ? definition.name : "null")} isn't in the Status Effect Database.");
            return;
        }

        RequestApplyServerRpc((ushort)definitionIndex, (byte)Mathf.Clamp(stacks, 1, byte.MaxValue), duration);
    }

    // [ServerRpc] requires ownership by default: only this character's owner can call it.
    [ServerRpc]
    void RequestApplyServerRpc(ushort definitionIndex, byte stacks, float duration)
    {
        StatusEffectDefinition definition = database != null ? database.Get(definitionIndex) : null;
        if (definition == null || definition.Category != StatusCategory.Buff)
        {
            Debug.LogWarning($"{name}: rejected a client request for status effect index {definitionIndex}.");
            return;
        }

        ApplyTimed(definition, Mathf.Min(stacks, definition.MaxStacks), duration, NetworkObject);
    }

    #endregion

    #region Server bookkeeping

    void HandleEffectChanged(StatusEffectDefinition definition)
    {
        RefreshModifiers(definition);
        RefreshNetEntry(definition);
    }

    // One heal (or mana/endurance gain, or bleed hit) per second for all effects together.
    void TickPeriodicEffects()
    {
        if (stats == null || stats.isDead || collection.Count == 0) return;

        Array.Clear(tickAmounts, 0, tickAmounts.Length);
        collection.AddPeriodicAmounts(stats, tickAmounts);

        int health = healthTicker.Add(tickAmounts[(int)PeriodicResource.Health]);
        if (health > 0) stats.GiveHeal(health, HealType.Flat);

        if (stats is PlayerStats player)
        {
            int mana = manaTicker.Add(tickAmounts[(int)PeriodicResource.Mana]);
            if (mana > 0) player.GiveMana(mana);

            int endurance = enduranceTicker.Add(tickAmounts[(int)PeriodicResource.Endurance]);
            if (endurance > 0) player.GiveEndurance(endurance);
        }

        // Last, because it can kill: nothing should heal a character in the tick it dies.
        int damage = damageTicker.Add(tickAmounts[(int)PeriodicResource.Damage]);
        if (damage > 0) stats.TakeDamage(damage, DamageType.Flat, FindDamageApplier(), transform.position, HitType.Bleed);
    }

    // Enemy and NPC death code expects a real attacker. If whoever applied the bleed has
    // despawned, the character is credited instead, as the old Debuff_Bleed always did.
    NetworkObject FindDamageApplier()
    {
        if (NetworkManager != null &&
            NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(lastDamageApplierId, out NetworkObject applier))
        {
            return applier;
        }
        return NetworkObject;
    }

    // Another component's OnNetworkSpawn (an NPC's passive, say) can add effects before this
    // one starts listening. Push those to the stats and the synced list now.
    void SyncEffectsAddedBeforeSpawn()
    {
        for (int i = 0; i < collection.Count; i++) HandleEffectChanged(collection.GetAt(i).Definition);
    }

    // Keeps exactly one combined modifier per stat bonus on CharacterStats, matching the current stacks.
    void RefreshModifiers(StatusEffectDefinition definition)
    {
        if (stats == null) return;

        int stacks = collection.GetStacks(definition);
        appliedModifiers.TryGetValue(definition, out StatModifier[] oldModifiers);
        StatModifier[] newModifiers = stacks > 0 ? BuildModifiers(definition, stacks) : null;

        if (!HasSameValues(oldModifiers, newModifiers))
        {
            if (oldModifiers != null) foreach (StatModifier modifier in oldModifiers) stats.RemoveModifier(modifier);
            if (newModifiers != null) foreach (StatModifier modifier in newModifiers) stats.AddModifier(modifier);
        }

        if (stacks > 0) appliedModifiers[definition] = newModifiers;
        else appliedModifiers.Remove(definition);
    }

    StatModifier[] BuildModifiers(StatusEffectDefinition definition, int stacks)
    {
        IReadOnlyList<StatusStatModifier> bonuses = definition.StatModifiers;
        ModSource source = definition.Category == StatusCategory.Debuff ? ModSource.Debuff : ModSource.Buff;
        var result = new StatModifier[bonuses.Count];

        for (int i = 0; i < bonuses.Count; i++)
        {
            float baseValue = stats.GetBaseValue(bonuses[i].Stat);
            result[i] = bonuses[i].ToStatModifier(stacks, baseValue, source);
        }

        return result;
    }

    bool HasSameValues(StatModifier[] a, StatModifier[] b)
    {
        int aLength = a?.Length ?? 0;
        int bLength = b?.Length ?? 0;
        if (aLength != bLength) return false;

        for (int i = 0; i < aLength; i++)
        {
            if (!a[i].Equals(b[i])) return false;
        }
        return true;
    }

    void RefreshNetEntry(StatusEffectDefinition definition)
    {
        ushort definitionIndex = (ushort)database.IndexOf(definition);
        int listIndex = FindNetIndex(definitionIndex);
        ActiveStatusEffect effect = collection.Find(definition);

        if (effect == null)
        {
            if (listIndex >= 0) netEffects.RemoveAt(listIndex);
            return;
        }

        StatusEffectNetEntry entry = new StatusEffectNetEntry
        {
            EndTime = effect.EndTime,
            Duration = effect.Duration,
            DefinitionIndex = definitionIndex,
            Stacks = (byte)Mathf.Min(effect.StackCount, byte.MaxValue)
        };

        if (listIndex >= 0) netEffects[listIndex] = entry; // the setter skips unchanged values
        else netEffects.Add(entry);
    }

    int FindNetIndex(ushort definitionIndex)
    {
        for (int i = 0; i < netEffects.Count; i++)
        {
            if (netEffects[i].DefinitionIndex == definitionIndex) return i;
        }
        return -1;
    }

    void HandleNetEffectsChanged(NetworkListEvent<StatusEffectNetEntry> change)
    {
        RecalculateControl(true);
        EffectsChanged?.Invoke();
    }

    // Built from the synced list, so the server and every client get the same flags from one path.
    void RecalculateControl(bool raiseEvent)
    {
        StatusControl flags = StatusControl.None;
        if (database != null)
        {
            for (int i = 0; i < netEffects.Count; i++)
            {
                StatusEffectDefinition definition = database.Get(netEffects[i].DefinitionIndex);
                if (definition != null) flags |= definition.Control;
            }
        }

        StatusControl oldFlags = control.Flags;
        if (control.Set(flags) && raiseEvent) ControlChanged?.Invoke(oldFlags, flags);
    }

    #endregion
}
