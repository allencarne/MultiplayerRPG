using Unity.Collections;
using UnityEngine;

// Mirrors this player's replicated look into the inventory preview while the panel is open.
// It only reads NetworkVariables and never writes them, so it can't cause desync or be used to cheat.
public class InventoryPlayerPreview : MonoBehaviour
{
    [SerializeField] PlayerPreviewDisplay display;
    [SerializeField] PlayerCustomization customization;
    [SerializeField] PlayerStats stats;
    [SerializeField] ItemList itemList;

    bool isSubscribed;

    void OnEnable()
    {
        if (!HasAllReferences()) return;
        Subscribe();
        Refresh();
    }

    void OnDisable() => Unsubscribe();

    void Subscribe()
    {
        customization.net_HairIndex.OnValueChanged += OnIndexChanged;
        customization.net_EyeIndex.OnValueChanged += OnIndexChanged;
        customization.net_HeadIndex.OnValueChanged += OnIndexChanged;
        customization.net_ChestIndex.OnValueChanged += OnIndexChanged;
        customization.net_LegsIndex.OnValueChanged += OnIndexChanged;
        customization.net_EquippedWeaponId.OnValueChanged += OnWeaponChanged;
        stats.net_bodyColor.OnValueChanged += OnColorChanged;
        stats.net_hairColor.OnValueChanged += OnColorChanged;
        stats.net_eyeColor.OnValueChanged += OnColorChanged;
        isSubscribed = true;
    }

    void Unsubscribe()
    {
        if (!isSubscribed) return;

        customization.net_HairIndex.OnValueChanged -= OnIndexChanged;
        customization.net_EyeIndex.OnValueChanged -= OnIndexChanged;
        customization.net_HeadIndex.OnValueChanged -= OnIndexChanged;
        customization.net_ChestIndex.OnValueChanged -= OnIndexChanged;
        customization.net_LegsIndex.OnValueChanged -= OnIndexChanged;
        customization.net_EquippedWeaponId.OnValueChanged -= OnWeaponChanged;
        stats.net_bodyColor.OnValueChanged -= OnColorChanged;
        stats.net_hairColor.OnValueChanged -= OnColorChanged;
        stats.net_eyeColor.OnValueChanged -= OnColorChanged;
        isSubscribed = false;
    }

    void OnIndexChanged(int oldValue, int newValue) => Refresh();
    void OnColorChanged(Color oldValue, Color newValue) => Refresh();
    void OnWeaponChanged(FixedString64Bytes oldValue, FixedString64Bytes newValue) => Refresh();

    void Refresh() => display.Show(BuildLook());

    CharacterLook BuildLook()
    {
        return new CharacterLook
        {
            SkinColor = stats.net_bodyColor.Value,
            HairColor = stats.net_hairColor.Value,
            EyeColor = stats.net_eyeColor.Value,
            HairStyleIndex = customization.net_HairIndex.Value,
            EyeStyleIndex = customization.net_EyeIndex.Value,
            HelmIndex = customization.net_HeadIndex.Value,
            ChestIndex = customization.net_ChestIndex.Value,
            LegsIndex = customization.net_LegsIndex.Value,
            Weapon = FindWeapon(customization.net_EquippedWeaponId.Value)
        };
    }

    Weapon FindWeapon(FixedString64Bytes weaponId)
    {
        if (weaponId.IsEmpty) return null;
        return itemList.GetItemById(weaponId) as Weapon;
    }

    bool HasAllReferences()
    {
        bool hasAll = display && customization && stats && itemList;
        if (!hasAll) Debug.LogError($"{name}: InventoryPlayerPreview is missing a reference. Check every field in the Inspector.");
        return hasAll;
    }
}
