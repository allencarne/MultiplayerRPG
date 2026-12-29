using UnityEngine;

// Every consumable applies one status effect: Regeneration for a health potion, Well Fed for food.
[CreateAssetMenu(menuName = "Scriptable Objects/Item/Item Type/Consumable")]
public class Consumable : Item
{
    [Header("Consumable Slot")]
    public ConsumableSlotType SlotType = ConsumableSlotType.Potion;

    [Header("Consumable Behaviour")]
    [Tooltip("Stacks to apply (Intensity effects only).")]
    public int Stacks = 1;

    [Tooltip("Seconds. Capped by the effect's Max Duration.")]
    public float Duration = 5f;

    [Tooltip("Flat amount for instant restores (mana / endurance)")]
    public float Amount = 0f;

    [Tooltip("The effect to apply, such as Regeneration or Well Fed.")]
    [SerializeField] StatusEffectDefinition statusEffect;

    public override void Use(Inventory _inventory, EquipmentManager _equipmentManager, InventorySlotData slotData)
    {
        _equipmentManager.ConsumableSlots.Equip(slotData);
    }

    public bool Apply(PlayerStats stats) => ApplyStatusEffect(stats);

    // The inventory still lives on the client, so this asks the server (roadmap step 5 moves it).
    bool ApplyStatusEffect(PlayerStats stats)
    {
        if (statusEffect == null)
        {
            Debug.LogWarning($"{name}: no Status Effect is assigned.");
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
