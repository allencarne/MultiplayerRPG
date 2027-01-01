using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class CharacterStats : NetworkBehaviour, IDamageable, IHealable, IStatTotals
{
    [Header("Health")]
    public NetworkVariable<float> net_BaseHealth = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<float> net_CurrentHealth = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<float> net_TotalHealth = new(writePerm: NetworkVariableWritePermission.Server);

    [Header("Health Regen")]
    public NetworkVariable<float> net_BaseHealthRegen = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalHealthRegen => GetTotal(StatType.HealthRegen, net_BaseHealthRegen);

    [Header("Recharge")]
    public NetworkVariable<float> net_BaseCDR = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalCDR => GetTotal(StatType.Recharge, net_BaseCDR);

    [Header("Dexterity")]
    public NetworkVariable<float> net_BaseAS = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalAS => GetTotal(StatType.Dexterity, net_BaseAS);

    [Header("Precision")]
    public NetworkVariable<float> net_BasePrecision = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalPrecision => GetTotal(StatType.Precision, net_BasePrecision);

    [Header("Ferocity")]
    public NetworkVariable<float> net_BaseFerocity = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalFerocity => GetTotal(StatType.Ferocity, net_BaseFerocity);

    [Header("Power")]
    public NetworkVariable<float> net_BaseDamage = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalDamage => GetTotal(StatType.Power, net_BaseDamage);

    [Header("Vamp")]
    public NetworkVariable<float> net_BaseVamp = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalVamp => GetTotal(StatType.Vamp, net_BaseVamp);

    [Header("Armor")]
    public NetworkVariable<float> net_BaseArmor = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalArmor => GetTotal(StatType.Armor, net_BaseArmor);

    [Header("Lethality")]
    public NetworkVariable<float> net_BaseLethality = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalLethality => GetTotal(StatType.Lethality, net_BaseLethality);

    [Header("Speed")]
    public NetworkVariable<float> net_BaseSpeed = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalSpeed => GetTotal(StatType.Speed, net_BaseSpeed);

    [Header("Variables")]
    public bool isDead;
    public float baseCritBonus = 0.5f;

    // Base values and modifiers live here; the Total* properties read from it.
    readonly StatBlock statBlock = new StatBlock();
    public IReadOnlyList<StatModifier> Modifiers => statBlock.Modifiers;

    // The server's copy of the modifiers is the official one. Netcode sends each change
    // to every client, and late joiners receive the full list on spawn.
    // NetworkLists must be created here (at declaration), not in OnNetworkSpawn.
    readonly NetworkList<StatModifier> netModifiers = new NetworkList<StatModifier>();

    // Same GameObject. Found on spawn if left empty; TakeDamage reads it for Immune.
    [SerializeField] StatusEffectController statusEffects;

    [Header("Events")]
    [HideInInspector] public UnityEvent<float> OnDamaged;
    [HideInInspector] public UnityEvent<int, HitType, NetworkObject> OnHitTaken;
    [HideInInspector] public UnityEvent<float> OnHealed;
    [HideInInspector] public UnityEvent OnDamageDealt;
    [HideInInspector] public UnityEvent<NetworkObject> OnCharacterDamaged;
    [HideInInspector] public UnityEvent<NetworkObject> OnCharacterDeath;
    [HideInInspector] public UnityEvent OnDeath;
    [HideInInspector] public UnityEvent<int, NetworkObject> OnCritDealt;
    [HideInInspector] public UnityEvent<int, NetworkObject> OnCritTaken;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (statusEffects == null) statusEffects = GetComponent<StatusEffectController>();

        // The server (and host) changes its StackBlock directly in AddModifier/RemoveModifier.
        if (IsServer) return;

        netModifiers.OnListChanged += HandleModifiersChanged;

        // Late joiners: the list already holds everything applied before we connected.
        RebuildModifiersFromNetwork();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsServer) netModifiers.OnListChanged -= HandleModifiersChanged;
        base.OnNetworkDespawn();
    }

    void HandleModifiersChanged(NetworkListEvent<StatModifier> change) => RebuildModifiersFromNetwork();

    // Copying the whole list (instead of replaying each add/remove event) means a client's
    // copy can never drift from the server's. Lists are small and change rarely, so this is cheap.
    void RebuildModifiersFromNetwork()
    {
        statBlock.ClearModifiers();
        for (int i = 0; i < netModifiers.Count; i++)
        {
            statBlock.AddModifier(netModifiers[i]);
        }
    }

    public int TakeDamage(float damage, DamageType damageType, NetworkObject attackerID, Vector2 position, HitType hitType = HitType.Normal)
    {
        // Return if not server or dead
        if (!IsServer) return 0;
        if (isDead) return 0;

        // Don't take Damage if Immune
        if (statusEffects != null && statusEffects.Has(StatusControl.Immune)) return 0;

        // Try to find CharacterStats on the object that dealt the damage
        CharacterStats attackerStats = null;
        if (attackerID != null) attackerStats = attackerID.GetComponent<CharacterStats>();

        // Get the attacker's Lethality
        float attackerLethality = attackerStats != null ? attackerStats.TotalLethality : 0f;

        // Calculate the amount of damage that should actually be dealt after armor and damage type are considered.
        float finalDamage = CalculateFinalDamage(damage, damageType, attackerLethality);

        // Round the calculated damage to the nearest whole number.
        int roundedDamage = Mathf.RoundToInt(finalDamage);

        // Subtract the final damage from the character's current health, but never allow health to go below zero.
        net_CurrentHealth.Value = Mathf.Max(net_CurrentHealth.Value - roundedDamage, 0);

        // Damaged/Dealt Events
        OnDamaged?.Invoke(roundedDamage);
        OnHitTaken?.Invoke(roundedDamage, hitType, attackerID);
        OnCharacterDamaged?.Invoke(attackerID);
        if (attackerStats != null) attackerStats.OnDamageDealt?.Invoke();

        // Check if the enemy is a dummy, if so, don't die
        Enemy enemy = GetComponent<Enemy>();
        if (enemy != null && enemy.Data.Enemy_Type == EnemyType.Dummy) return 0;

        // Check whether the character's health has reached zero.
        if (net_CurrentHealth.Value <= 0)
        {
            // Mark the character as dead.
            isDead = true;

            // Death Events
            OnDeath?.Invoke();
            OnCharacterDeath?.Invoke(attackerID);
        }

        // Return the amount of damage that was actually dealt.
        return roundedDamage;
    }

    private float CalculateFinalDamage(float baseDamage, DamageType damageType, float attackerLethality = 0f)
    {
        // Apply attacker's flat lethality as armor penetration (subtract from target armor)
        float armor = TotalArmor - attackerLethality;

        // Clamp armor to a minimum of -99 to prevent division by zero or negative damage multipliers.
        if (armor <= -99f) armor = -99f;

        // Calculate the damage multiplier based on the target's armor
        float armorMultiplier = 100f / (100f + armor);

        switch (damageType)
        {
            case DamageType.Flat: return baseDamage * armorMultiplier;
            case DamageType.True: return baseDamage;
            case DamageType.PercentMaxHealth: return net_TotalHealth.Value * (baseDamage / 100f) * armorMultiplier;
            case DamageType.PercentMaxHealthTrue: return net_TotalHealth.Value * (baseDamage / 100f);

            case DamageType.PercentMissingHealth:
                {
                    float missing = net_TotalHealth.Value - net_CurrentHealth.Value;
                    return missing * (baseDamage / 100f) * armorMultiplier;
                }

            case DamageType.PercentMissingHealthTrue:
                {
                    float missing = net_TotalHealth.Value - net_CurrentHealth.Value;
                    return missing * (baseDamage / 100f);
                }

            case DamageType.PercentCurrentHealth: return net_CurrentHealth.Value * (baseDamage / 100f) * armorMultiplier;
            case DamageType.PercentCurrentHealthTrue: return net_CurrentHealth.Value * (baseDamage / 100f);
            default: return baseDamage;
        }
    }

    public void GiveHeal(float healAmount, HealType healType)
    {
        // Only the server is allowed to modify health.
        if (!IsServer) return;
        if (isDead) return;

        // Check whether the heal should be calculated as a percentage.
        if (healType == HealType.Percentage)
        {
            // Convert the percentage into an actual amount based on maximum health.
            healAmount = net_TotalHealth.Value * (healAmount / 100f);
        }

        // Calculate how much health the character is currently missing.
        float missingHealth = net_TotalHealth.Value - net_CurrentHealth.Value;

        // Make sure the heal cannot restore more health than the character is missing.
        float actualHeal = Mathf.Min(healAmount, missingHealth);

        // Round the final healing amount to the nearest whole number.
        int roundedHeal = Mathf.RoundToInt(actualHeal);

        // At full health: no "0" number and no green flash.
        if (roundedHeal <= 0) return;

        // Add the healing amount to the character's current health.
        net_CurrentHealth.Value += roundedHeal;

        // Tell anything listening that the character was healed and provide the amount healed.
        OnHealed?.Invoke(roundedHeal);
    }

    #region Modifiers

    public void AddModifier(StatModifier modifier)
    {
        // Only the server is allowed to modify the list of modifiers.
        if (!IsServer)
        {
            Debug.LogError($"{name}: AddModifier must run on the server. Ignored {modifier.modType} {modifier.statType} {modifier.value}.");
            return;
        }

        // Add the modifier to the networked list and the local stat block.
        netModifiers.Add(modifier);
        statBlock.AddModifier(modifier);

        // Flat Health modifiers also raise current health, so equipping gear doesn't leave you "missing" health.
        if (modifier.statType == StatType.Health && modifier.modType == ModType.Flat)
        {
            ApplyCurrentHealthChange(modifier.value);
        }
    }

    public void RemoveModifier(StatModifier modifier)
    {
        // Only the server is allowed to modify the list of modifiers.
        if (!IsServer)
        {
            Debug.LogError($"{name}: RemoveModifier must run on the server. Ignored {modifier.modType} {modifier.statType} {modifier.value}.");
            return;
        }

        // Only adjust health for a modifier that was actually applied.
        if (!netModifiers.Remove(modifier)) return;
        statBlock.RemoveModifier(modifier);

        // Flat Health modifiers also lower current health, so unequipping gear doesn't leave you with "extra" health.
        if (modifier.statType == StatType.Health && modifier.modType == ModType.Flat)
        {
            ApplyCurrentHealthChange(-modifier.value);
        }
    }

    public float GetModifier(StatType type, ModSource? source = null) => statBlock.GetFlat(type, source);

    public float GetPercentModifier(StatType type, ModSource? source = null) => statBlock.GetPercent(type, source);

    /// <summary>A stat's total from its base and one source's modifiers, such as gear only (no buffs or debuffs).</summary>
    public float GetTotalFrom(StatType stat, ModSource source)
    {
        statBlock.SetBase(stat, GetBaseValue(stat));
        return statBlock.GetTotalFrom(stat, source);
    }

    // Base value (no gear or buffs) for any stat. Status effects that scale with a base stat use it,
    // e.g. Might: +10% of base Power per stack.
    public virtual float GetBaseValue(StatType stat)
    {
        switch (stat)
        {
            case StatType.Health: return net_BaseHealth.Value;
            case StatType.HealthRegen: return net_BaseHealthRegen.Value;
            case StatType.Recharge: return net_BaseCDR.Value;
            case StatType.Dexterity: return net_BaseAS.Value;
            case StatType.Precision: return net_BasePrecision.Value;
            case StatType.Ferocity: return net_BaseFerocity.Value;
            case StatType.Power: return net_BaseDamage.Value;
            case StatType.Vamp: return net_BaseVamp.Value;
            case StatType.Armor: return net_BaseArmor.Value;
            case StatType.Lethality: return net_BaseLethality.Value;
            case StatType.Speed: return net_BaseSpeed.Value;
            default:
                Debug.LogWarning($"{name}: {GetType().Name} has no base value for {stat}.");
                return 0f;
        }
    }

    // Base + gear + buffs for any stat, so data assets can scale with a stat chosen in the Inspector.
    public float GetTotalValue(StatType stat)
    {
        statBlock.SetBase(stat, GetBaseValue(stat));
        return statBlock.GetTotal(stat);
    }

    // Copies the networked base value into the block before reading, so the total is right
    // no matter when or where the base was last written (server or client, before or after spawn).
    protected float GetTotal(StatType stat, NetworkVariable<float> baseValue)
    {
        statBlock.SetBase(stat, baseValue.Value);
        return statBlock.GetTotal(stat);
    }

    #endregion

    #region Stats

    public void IncreaseStat(StatType stat, float amount) => ModifyBaseStat(stat, Mathf.Abs(amount));
    public void DecreaseStat(StatType stat, float amount) => ModifyBaseStat(stat, -Mathf.Abs(amount));

    public void ModifyBaseStat(StatType stat, float amount)
    {
        // Check whether this code is currently running on the server.
        if (IsServer)
        {
            // The server can directly apply the stat change.
            ApplyStatChange(stat, amount);
        }
        else
        {
            // Ask the server to apply the stat change because clients cannot directly modify these NetworkVariables.
            ModifyBaseStatServerRPC(stat, amount);
        }
    }

    [ServerRpc]
    void ModifyBaseStatServerRPC(StatType stat, float amount)
    {
        ApplyStatChange(stat, amount);
    }

    protected virtual void ApplyStatChange(StatType stat, float amount)
    {
        switch (stat)
        {
            case StatType.Power: net_BaseDamage.Value += amount; break;
            case StatType.Dexterity: net_BaseAS.Value += amount; break;
            case StatType.Recharge: net_BaseCDR.Value += amount; break;
            case StatType.Speed: net_BaseSpeed.Value += amount; break;
            case StatType.Armor: net_BaseArmor.Value += amount; break;
            case StatType.Vamp: net_BaseVamp.Value += amount; break;
            case StatType.HealthRegen: net_BaseHealthRegen.Value += amount; break;

            case StatType.Health:
                net_BaseHealth.Value += amount;
                net_CurrentHealth.Value += amount;
                RecalculateTotalHealth(GetModifier(StatType.Health));
                break;

            default: Debug.LogWarning($"{GetType().Name} has no handling for {stat}."); break;
        }
    }

    #endregion

    #region Health

    void ApplyCurrentHealthChange(float amount)
    {
        // Change the character's current health by the supplied amount.
        net_CurrentHealth.Value += amount;

        // Recalculate maximum health because a Health modifier may have changed.
        RecalculateTotalHealth(GetModifier(StatType.Health));
    }

    public void RecalculateTotalHealth(float modHealth)
    {
        // Only the server is allowed to update the total health NetworkVariable.
        if (!IsServer) return;

        // Calculate maximum health by adding base health and all flat Health modifiers.
        net_TotalHealth.Value = net_BaseHealth.Value + modHealth;
    }

    #endregion
}
