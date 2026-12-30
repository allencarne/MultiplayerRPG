using UnityEngine;

// Builds a CharacterLook from an NPC's data, so the dialogue and quest windows can film the NPC with
// the same preview rig the inventory uses for the player. Reads data only.
public class NPCLookBuilder
{
    /// <returns>The NPC's look, or null if its data or customization colours are missing.</returns>
    public CharacterLook Build(NPCData data, CharacterCustomizationData customization)
    {
        if (data == null || customization == null) return null;

        return new CharacterLook
        {
            SkinColor = PickColor(customization.skinColors, data.skinColorIndex),
            HairColor = PickColor(customization.hairColors, data.hairColorIndex),
            EyeColor = PickColor(customization.eyeColors, data.eyeColorIndex),
            HairStyleIndex = data.hairStyleIndex,
            EyeStyleIndex = data.eyeStyleIndex,
            HelmIndex = data.HelmIndex,
            ChestIndex = data.ChestIndex,
            LegsIndex = data.LegsIndex,
            WeaponSprite = data.Weapon,
            WeaponType = data.WeaponType,
        };
    }

    Color PickColor(Color[] colors, int index)
    {
        if (colors == null || colors.Length == 0) return Color.white;
        return colors[Mathf.Clamp(index, 0, colors.Length - 1)];
    }
}
