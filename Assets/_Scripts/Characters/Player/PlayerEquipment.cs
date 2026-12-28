using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerEquipment : NetworkBehaviour
{
    [SerializeField] ItemList itemList;

    [Header("Player")]
    PlayerCustomization custom;
    PlayerStats stats;
    PlayerSave save;
    public bool IsWeaponEquipped = false;

    // Server only: the modifiers each equipment slot has applied, so a slot's old
    // modifiers come off exactly once when its item changes.
    readonly Dictionary<EquipmentType, StatModifier[]> appliedSlotModifiers = new Dictionary<EquipmentType, StatModifier[]>();

    // Cap on modifiers per item, so a modified client can't send huge arrays. Set it to your real maximum.
    const int MaxModifiersPerItem = 10;

    private void Awake()
    {
        custom = GetComponent<PlayerCustomization>();
        stats = GetComponent<PlayerStats>();
        save = GetComponent<PlayerSave>();
    }

    public void OnEquipmentChanged(InventorySlotData newSlot, InventorySlotData oldSlot, bool applyModifiers = true)
    {
        Equipment newItem = newSlot?.item as Equipment;
        Equipment oldItem = oldSlot?.item as Equipment;

        if (newItem != null)
        {
            if (applyModifiers)
            {
                // The old item in this slot is replaced as part of the same call.
                SetSlotModifiers(newItem.equipmentType, newSlot.modifiers);
            }

            if (newItem is Weapon newWeapon)
            {
                EquipWeapon(newWeapon);
            }
            else
            {
                if (IsServer)
                {
                    EquipArmor(newItem.equipmentType, newItem.AnimationIndex);
                }
                else
                {
                    EquipArmorServerRPC(newItem.equipmentType, newItem.AnimationIndex);
                }
            }
        }
        else
        {
            if (applyModifiers)
            {
                SetSlotModifiers(oldItem.equipmentType, null);
            }

            if (oldItem is Weapon oldWeapon)
            {
                UnequipWeapon();
            }
            else
            {
                if (IsServer)
                {
                    UnEquipArmor(oldItem.equipmentType);
                }
                else
                {
                    UnEquipArmorServerRPC(oldItem.equipmentType);
                }
            }
        }
    }

    private void EquipWeapon(Weapon newWeapon)
    {
        IsWeaponEquipped = true;

        if (IsServer)
        {
            custom.net_EquippedWeaponId.Value = newWeapon.ITEM_ID;
        }
        else
        {
            EquipWeaponServerRPC(newWeapon.ITEM_ID);
        }
    }

    [ServerRpc]
    void EquipWeaponServerRPC(FixedString64Bytes itemId)
    {
        custom.net_EquippedWeaponId.Value = itemId;
    }

    private void UnequipWeapon()
    {
        IsWeaponEquipped = false;

        if (IsServer)
        {
            custom.net_EquippedWeaponId.Value = default;
        }
        else
        {
            UnequipWeaponServerRPC();
        }
    }

    [ServerRpc]
    void UnequipWeaponServerRPC()
    {
        custom.net_EquippedWeaponId.Value = default;
    }

    void EquipArmor(EquipmentType type, int index)
    {
        switch (type)
        {
            case EquipmentType.Head: custom.net_HeadIndex.Value = index; break;
            case EquipmentType.Chest: custom.net_ChestIndex.Value = index; break;
            case EquipmentType.Legs: custom.net_LegsIndex.Value = index; break;
        }
    }

    [ServerRpc]
    void EquipArmorServerRPC(EquipmentType type, int index)
    {
        EquipArmor(type, index);
    }

    void UnEquipArmor(EquipmentType type)
    {
        switch (type)
        {
            case EquipmentType.Head: custom.net_HeadIndex.Value = 0; break;
            case EquipmentType.Chest: custom.net_ChestIndex.Value = 0; break;
            case EquipmentType.Legs: custom.net_LegsIndex.Value = 0; break;
        }
    }

    [ServerRpc]
    void UnEquipArmorServerRPC(EquipmentType type)
    {
        UnEquipArmor(type);
    }

    // Runs on the owning client (or host). The server does the actual stat change.
    void SetSlotModifiers(EquipmentType slot, List<StatModifier> modifiers)
    {
        StatModifier[] array = modifiers != null ? modifiers.ToArray() : System.Array.Empty<StatModifier>();

        if (IsServer)
        {
            ApplySlotModifiers(slot, array);
        }
        else
        {
            SetSlotModifiersServerRpc(slot, array);
        }

        save.SaveStats();
    }

    // Owner-only by default (RequireOwnership = true), so a client can only change its own gear.
    [ServerRpc]
    void SetSlotModifiersServerRpc(EquipmentType slot, StatModifier[] modifiers)
    {
        ApplySlotModifiers(slot, modifiers);
    }

    void ApplySlotModifiers(EquipmentType slot, StatModifier[] modifiers)
    {
        if (!IsSlotRequestValid(slot, modifiers)) return;

        if (appliedSlotModifiers.TryGetValue(slot, out StatModifier[] previous))
        {
            for (int i = 0; i < previous.Length; i++) stats.RemoveModifier(previous[i]);
        }

        for (int i = 0; i < modifiers.Length; i++)
        {
            // The server sets the source itself instead of trusting the client's value.
            modifiers[i].source = ModSource.Equipment;
            stats.AddModifier(modifiers[i]);
        }

        appliedSlotModifiers[slot] = modifiers;
    }

    // Rejects data that would break the server (a bad enum would index past StatBlock's arrays).
    bool IsSlotRequestValid(EquipmentType slot, StatModifier[] modifiers)
    {
        if (!System.Enum.IsDefined(typeof(EquipmentType), slot) || modifiers.Length > MaxModifiersPerItem)
        {
            Debug.LogWarning($"{name}: rejected equipment modifiers for slot {slot} ({modifiers.Length} modifiers).");
            return false;
        }

        for (int i = 0; i < modifiers.Length; i++)
        {
            StatModifier mod = modifiers[i];
            bool isValid = System.Enum.IsDefined(typeof(StatType), mod.statType)
                && System.Enum.IsDefined(typeof(ModType), mod.modType)
                && !float.IsNaN(mod.value) && !float.IsInfinity(mod.value);

            if (!isValid)
            {
                Debug.LogWarning($"{name}: rejected an invalid equipment modifier in slot {slot}.");
                return false;
            }
        }

        return true;
    }

    [ServerRpc]
    public void DropItemServerRPC(FixedString64Bytes itemId, int quantity, ItemRarity rarity, ItemQuality quality, StatModifier[] modifiers, Vector3 dropPosition)
    {
        Item item = itemList.GetItemById(itemId);

        if (item == null)
        {
            Debug.LogError($"Failed to find item with ID: {itemId}");
            return;
        }

        GameObject dropped = Instantiate(item.Prefab, dropPosition, Quaternion.identity);
        ItemStatGenerator gen = dropped.GetComponent<ItemStatGenerator>();

        gen.Item = item;

        NetworkObject netObj = dropped.GetComponent<NetworkObject>();
        netObj.Spawn();

        gen.net_ItemRarity.Value = rarity;
        gen.net_ItemQuality.Value = quality;
        gen.net_Quantity.Value = quantity;
        gen.SetRolledModifiers(new List<StatModifier>(modifiers));
    }
}
