using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Item/Item Type/Consumable")]
public class Consumable : Item
{
    public enum ConsumableAction
    {
        HealthRegen,
        ManaRegen,
        EnduranceRegen,
        StatusEffect // was Buff_Might; keep it last, assets store the number
    }

    [Header("Consumable Slot")]
    public ConsumableSlotType SlotType = ConsumableSlotType.Potion;

    [Header("Consumable Behaviour")]
    public ConsumableAction Action = ConsumableAction.HealthRegen;

    [Tooltip("Stacks applied for stackable buffs (e.g. regen or might)")]
    public int Stacks = 1;

    [Tooltip("Duration in seconds for duration-based buffs. Use negative duration for fixed stacks where supported.")]
    public float Duration = 5f;

    [Tooltip("Flat amount for instant restores (mana / endurance)")]
    public float Amount = 0f;

    [Tooltip("For the Status Effect action: the effect to apply, such as Well Fed.")]
    [SerializeField] StatusEffectDefinition statusEffect;

    public override void Use(Inventory _inventory, EquipmentManager _equipmentManager, InventorySlotData slotData)
    {
        _equipmentManager.ConsumableSlots.Equip(slotData);
    }

    public bool Apply(PlayerStats stats)
    {
        if (Action == ConsumableAction.StatusEffect) return ApplyStatusEffect(stats);

        Buffs buffs = stats.GetComponent<Buffs>();
        if (buffs == null)
        {
            Debug.LogWarning("Consumable.Apply: no Buffs found on target.");
            return false;
        }

        switch (Action)
        {
            case ConsumableAction.HealthRegen:
                if (buffs.regeneration == null) return false;
                buffs.regeneration.StartBuff(Stacks, Duration);
                return true;

            case ConsumableAction.ManaRegen:
                if (buffs.replenishment == null) return false;
                buffs.replenishment.StartBuff(Stacks, Duration);
                return true;

            case ConsumableAction.EnduranceRegen:
                if (buffs.resurgence == null) return false;
                buffs.resurgence.StartBuff(Stacks, Duration);
                return true;
        }

        return false;
    }

    // The inventory still lives on the client, so this asks the server (roadmap step 5 moves it).
    bool ApplyStatusEffect(PlayerStats stats)
    {
        if (statusEffect == null)
        {
            Debug.LogWarning($"{name}: the Status Effect action has no Status Effect assigned.");
            return false;
        }

        if (!stats.TryGetComponent(out StatusEffectController status))
        {
            Debug.LogWarning($"{name}: {stats.name} has no StatusEffectController.");
            return false;
        }

        status.RequestApplyFromOwner(statusEffect, Stacks, Duration);
        return true;
    }
}

public enum ConsumableSlotType
{
    Potion,
    Food
}
