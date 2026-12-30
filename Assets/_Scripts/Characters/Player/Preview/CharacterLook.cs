using UnityEngine;

// Everything needed to draw a player, with no networking or save code in it,
// so menus (save slots) and the inventory (live player) can share one preview.
public class CharacterLook
{
    public Color SkinColor { get; set; } = Color.white;
    public Color HairColor { get; set; } = Color.white;
    public Color EyeColor { get; set; } = Color.white;

    public int HairStyleIndex { get; set; }
    public int EyeStyleIndex { get; set; }

    // Same numbers the Animator states and helm list use: 0 = nothing worn.
    public int HelmIndex { get; set; }
    public int ChestIndex { get; set; }
    public int LegsIndex { get; set; }

    public Weapon Weapon { get; set; } // null = unarmed

    // For characters whose weapon is a sprite rather than an item, such as NPCs. Used only when Weapon is null.
    public Sprite WeaponSprite { get; set; }
    public WeaponType WeaponType { get; set; } = WeaponType.Sword;
}
