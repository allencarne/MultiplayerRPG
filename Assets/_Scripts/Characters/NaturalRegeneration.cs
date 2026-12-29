using Unity.Netcode;
using UnityEngine;

// Regen every character has. The regen stats are amounts per second.
// Health: only out of combat, shown by the Resting effect (particles), plus the usual heal
// numbers and green flash. Mana and endurance: always. Server only; the values sync through stats.
public class NaturalRegeneration : NetworkBehaviour
{
    const float TickInterval = 1f;

    [SerializeField] CharacterStats stats;
    [SerializeField] CharacterCombat combat;
    [SerializeField] StatusEffectController statusEffects;
    [Tooltip("Hidden effect held while healing out of combat, for its particle. Optional.")]
    [SerializeField] StatusEffectDefinition restingEffect;

    readonly ResourceTicker healthTicker = new ResourceTicker();
    readonly ResourceTicker manaTicker = new ResourceTicker();
    readonly ResourceTicker enduranceTicker = new ResourceTicker();
    PlayerStats playerStats;
    int restingLinkKey;
    float nextTickTime;

    void Awake()
    {
        if (stats == null) TryGetComponent(out stats);
        if (combat == null) TryGetComponent(out combat);
        if (statusEffects == null) TryGetComponent(out statusEffects);
        playerStats = stats as PlayerStats;

        if (stats == null) Debug.LogError($"{name}: NaturalRegeneration needs a CharacterStats.");
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer || statusEffects == null || restingEffect == null) return;

        if (statusEffects.Database == null || statusEffects.Database.IndexOf(restingEffect) < 0)
        {
            Debug.LogError($"{name}: {restingEffect.name} isn't in the Status Effect Database, so Resting won't show.");
            restingEffect = null;
            return;
        }

        restingLinkKey = statusEffects.CreateLinkKey();
    }

    void Update()
    {
        if (!IsServer || stats == null || Time.time < nextTickTime) return;
        nextTickTime = Time.time + TickInterval;

        bool isResting = CanRestoreHealth();
        SetResting(isResting);
        if (stats.isDead) return;

        if (isResting) RestoreHealth();
        if (playerStats != null) RestoreManaAndEndurance();
    }

    bool CanRestoreHealth()
    {
        bool isOutOfCombat = combat == null || !combat.InCombat.Value;
        return !stats.isDead && isOutOfCombat && stats.net_CurrentHealth.Value < stats.net_TotalHealth.Value;
    }

    void RestoreHealth()
    {
        int amount = healthTicker.Add(stats.TotalHealthRegen);
        if (amount > 0) stats.GiveHeal(amount, HealType.Flat);
    }

    void RestoreManaAndEndurance()
    {
        if (playerStats.net_CurrentMana.Value < playerStats.TotalMana)
        {
            int mana = manaTicker.Add(playerStats.TotalManaRegen);
            if (mana > 0) playerStats.GiveMana(mana);
        }

        if (playerStats.net_CurrentEndurance.Value < playerStats.TotalEndurance)
        {
            int endurance = enduranceTicker.Add(playerStats.TotalEnduranceRegen);
            if (endurance > 0) playerStats.GiveEndurance(endurance);
        }
    }

    // Setting the same value again is a cheap no-op, so this can run every tick.
    void SetResting(bool isResting)
    {
        if (statusEffects == null || restingEffect == null) return;
        statusEffects.SetLinkedStacks(restingEffect, restingLinkKey, isResting ? 1 : 0);
    }
}
