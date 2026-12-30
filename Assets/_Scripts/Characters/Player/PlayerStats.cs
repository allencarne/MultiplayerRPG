using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class PlayerStats : CharacterStats
{
    public PlayerScalingData ScalingData;

    [Header("Customization")]
    public NetworkVariable<int> net_CharacterSlot = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<FixedString32Bytes> net_playerName = new NetworkVariable<FixedString32Bytes>(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<Color> net_bodyColor = new NetworkVariable<Color>(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<Color> net_hairColor = new NetworkVariable<Color>(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<Color> net_eyeColor = new NetworkVariable<Color>(writePerm: NetworkVariableWritePermission.Server);

    [Header("Player Stats")]
    public NetworkVariable<int> PlayerLevel = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<float> CurrentExperience = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<float> RequiredExperience = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<int> AttributePoints = new(writePerm: NetworkVariableWritePermission.Server);

    [Header("Endurance")]
    public NetworkVariable<float> net_BaseEndurance = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<float> net_CurrentEndurance = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalEndurance => GetTotal(StatType.Endurance, net_BaseEndurance);

    [Header("Endurance Regen")]
    public NetworkVariable<float> net_BaseEnduranceRegen = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalEnduranceRegen => GetTotal(StatType.EnduranceRegen, net_BaseEnduranceRegen);

    [Header("Mana")]
    public NetworkVariable<float> net_BaseMana = new(writePerm: NetworkVariableWritePermission.Server);
    public NetworkVariable<float> net_CurrentMana = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalMana => GetTotal(StatType.Mana, net_BaseMana);

    [Header("Mana Regen")]
    public NetworkVariable<float> net_BaseManaRegen = new(writePerm: NetworkVariableWritePermission.Server);
    public float TotalManaRegen => GetTotal(StatType.ManaRegen, net_BaseManaRegen);

    [Header("Currency")]
    public float Coins;

    public NetworkVariable<int> net_DamageSkin = new(writePerm: NetworkVariableWritePermission.Server);

    [HideInInspector] public UnityEvent<float> OnManaRestored;
    [HideInInspector] public UnityEvent<float> OnEndurnaceRestored;

    public enum PlayerClass
    {
        Beginner,
        Warrior,
        Magician,
        Archer,
        Rogue
    }

    public PlayerClass playerClass;

    [Header("Attribute Points")]
    [Tooltip("The server checks attribute point spending against these definitions.")]
    [SerializeField] private StatCatalog statCatalog;
    private readonly AttributePointRules attributePointRules = new AttributePointRules();

    public UnityEvent OnAPGained;

    /// <summary>
    /// Asks the server to spend attribute points on one stat. The server checks the points and the
    /// stat itself, so a modified client can't raise stats it hasn't paid for.
    /// </summary>
    public void SpendAttributePoints(StatType stat, int points)
    {
        if (IsServer) ApplyAttributePoints(stat, points);
        else SpendAttributePointsServerRpc(stat, points);
    }

    [ServerRpc]
    void SpendAttributePointsServerRpc(StatType stat, int points) => ApplyAttributePoints(stat, points);

    // The amount per point comes from the server's own copy of the stat catalog, never from the client.
    void ApplyAttributePoints(StatType stat, int points)
    {
        StatDefinition definition = statCatalog != null ? statCatalog.Find(stat) : null;
        if (!attributePointRules.CanSpend(definition, points, AttributePoints.Value, out string reason))
        {
            Debug.LogWarning($"{name}: refused to spend attribute points on {stat}: {reason}.", this);
            return;
        }

        AttributePoints.Value -= points;
        ApplyStatChange(stat, attributePointRules.GetIncrease(definition, points));
    }

    public void ConsumeAttributePoints(int amount)
    {
        if (IsServer)
        {
            AttributePoints.Value -= amount;
        }
        else
        {
            ConsumeAttributePointsServerRPC(amount);
        }
    }

    [ServerRpc]
    void ConsumeAttributePointsServerRPC(int amount)
    {
        AttributePoints.Value -= amount;
    }

    public void IncreaseAttribuePoints()
    {
        if (IsServer)
        {
            AttributePoints.Value += ScalingData.AttributePointsPerLevel;
            OnAPGained?.Invoke();
        }
        else
        {
            IncreaseAttribuePointsServerRPC(ScalingData.AttributePointsPerLevel);
        }
    }

    [ServerRpc]
    void IncreaseAttribuePointsServerRPC(int amount)
    {
        AttributePoints.Value += amount;
        OnAPGained?.Invoke();
    }

    protected override void ApplyStatChange(StatType stat, float amount)
    {
        switch (stat)
        {
            case StatType.Mana: net_BaseMana.Value += amount; break;
            case StatType.ManaRegen: net_BaseManaRegen.Value += amount; break;
            case StatType.Endurance: net_BaseEndurance.Value += amount; break;
            case StatType.EnduranceRegen: net_BaseEnduranceRegen.Value += amount; break;
            default: base.ApplyStatChange(stat, amount); break;
        }
    }

    public override float GetBaseValue(StatType stat)
    {
        switch (stat)
        {
            case StatType.Endurance: return net_BaseEndurance.Value;
            case StatType.EnduranceRegen: return net_BaseEnduranceRegen.Value;
            case StatType.Mana: return net_BaseMana.Value;
            case StatType.ManaRegen: return net_BaseManaRegen.Value;
            default: return base.GetBaseValue(stat);
        }
    }

    public void GiveMana(float manaAmount)
    {
        if (!IsServer) return;
        if (isDead) return;

        float missingMana = TotalMana - net_CurrentMana.Value;
        float actualMana = Mathf.Min(manaAmount, missingMana);
        int roundedMana = Mathf.RoundToInt(actualMana);

        if (roundedMana <= 0) return;

        net_CurrentMana.Value = Mathf.Min(net_CurrentMana.Value + roundedMana, TotalMana);

        OnManaRestored?.Invoke(roundedMana);
    }

    public void GiveEndurance(float enduranceAmount)
    {
        // Only the server is allowed to modify endurance.
        if (!IsServer) return;
        if (isDead) return;

        // Calculate how much endurance the character is currently missing.
        float missingEndurance = TotalEndurance - net_CurrentEndurance.Value;

        // Make sure the heal cannot restore more endurance than the character is missing.
        float actualEndurance = Mathf.Min(enduranceAmount, missingEndurance);

        // Round the final endurance amount to the nearest whole number.
        int roundedEndurance = Mathf.RoundToInt(actualEndurance);

        // Add the endurance amount to the character's current endurance.
        net_CurrentEndurance.Value += roundedEndurance;

        // Event
        OnEndurnaceRestored?.Invoke(roundedEndurance);
    }
}