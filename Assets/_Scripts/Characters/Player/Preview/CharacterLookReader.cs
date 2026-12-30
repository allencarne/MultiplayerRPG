using UnityEngine;

// Builds a CharacterLook from a save slot without spawning a player.
// Reads the same keys PlayerSave / CharacterCreator / EquipmentManager write; it never writes.
public class CharacterLookReader
{
    readonly CharacterCustomizationData customizationData;
    readonly ItemList itemList;

    public CharacterLookReader(CharacterCustomizationData customizationData, ItemList itemList)
    {
        this.customizationData = customizationData;
        this.itemList = itemList;
    }

    public CharacterLook ReadSlot(int slot)
    {
        return new CharacterLook
        {
            SkinColor = PickColor(customizationData.skinColors, PlayerPrefs.GetInt($"Character{slot}SkinColor")),
            HairColor = PickColor(customizationData.hairColors, PlayerPrefs.GetInt($"Character{slot}HairColor")),
            EyeColor = PickColor(customizationData.eyeColors, PlayerPrefs.GetInt($"Character{slot}EyeColor")),
            HairStyleIndex = PlayerPrefs.GetInt($"Character{slot}HairStyle"),
            EyeStyleIndex = PlayerPrefs.GetInt($"Character{slot}EyeStyle"),
            HelmIndex = ReadArmorIndex(slot, EquipmentType.Head),
            ChestIndex = ReadArmorIndex(slot, EquipmentType.Chest),
            LegsIndex = ReadArmorIndex(slot, EquipmentType.Legs),
            Weapon = ReadSavedEquipment(slot, EquipmentType.Weapon) as Weapon
        };
    }

    int ReadArmorIndex(int slot, EquipmentType type)
    {
        Equipment item = ReadSavedEquipment(slot, type);
        return item != null ? item.AnimationIndex : 0;
    }

    // Saved format (PlayerSave.SaveEquipment): "ItemName|Rarity|Quality|mods". Only the name matters here.
    Equipment ReadSavedEquipment(int slot, EquipmentType type)
    {
        string key = $"Character{slot}_EquipmentSlot_{(int)type}";
        if (!PlayerPrefs.HasKey(key)) return null;

        string saved = PlayerPrefs.GetString(key);
        int bar = saved.IndexOf('|');
        string itemName = bar >= 0 ? saved.Substring(0, bar) : saved;
        if (string.IsNullOrWhiteSpace(itemName)) return null;

        Equipment item = itemList.GetItemByName(itemName) as Equipment;
        if (item == null) Debug.LogWarning($"CharacterLookReader: '{itemName}' saved in slot {slot} is not Equipment in the ItemList.");
        return item;
    }

    Color PickColor(Color[] colors, int index)
    {
        if (colors == null || colors.Length == 0) return Color.white;
        return colors[Mathf.Clamp(index, 0, colors.Length - 1)];
    }
}
