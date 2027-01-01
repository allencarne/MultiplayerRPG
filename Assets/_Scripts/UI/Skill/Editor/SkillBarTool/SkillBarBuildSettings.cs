using System;
using UnityEngine;

/// <summary>Sizes and colours the one-time Skill Bar Tool uses on the desktop skill bar.</summary>
[Serializable]
public class SkillBarBuildSettings
{
    [Header("Key labels")]
    [Tooltip("The key label is a square this many UI pixels wide, in the slot's top-left corner.")]
    [SerializeField, Min(4f)] private float keyLabelPixels = 9f;
    [Tooltip("Gap between the key label and the slot's edge.")]
    [SerializeField, Min(0f)] private float keyLabelInset = 1f;
    [Tooltip("Flat background behind the glyph, so it reads over any icon.")]
    [SerializeField] private Color keyLabelBackground = Color.black;
    [Tooltip("The biggest the glyph gets. It shrinks to fit the square, keeping its shape.")]
    [SerializeField, Min(1f)] private float glyphMaxFontSize = 8f;

    [Header("Potion and food")]
    [Tooltip("Potion and food slots, smaller than the 26 px skill slots since they're used less.")]
    [SerializeField, Min(8f)] private float consumablePixels = 20f;
    [SerializeField] private string consumableFrameSprite = "Assets/Art/Icons/Skill Icons/Spr_Icon_Skill_Consumable_Transparent.png";
    [SerializeField] private Color consumableFrameColor = new Color(0.77254903f, 0.88235295f, 0.64705884f, 1f);

    [Header("Bar")]
    [Tooltip("Gap between slots.")]
    [SerializeField, Min(0f)] private float slotSpacing = 4f;

    public float KeyLabelPixels => keyLabelPixels;
    public float KeyLabelInset => keyLabelInset;
    public Color KeyLabelBackground => keyLabelBackground;
    public float GlyphMaxFontSize => glyphMaxFontSize;
    public float ConsumablePixels => consumablePixels;
    public string ConsumableFrameSprite => consumableFrameSprite;
    public Color ConsumableFrameColor => consumableFrameColor;
    public float SlotSpacing => slotSpacing;
}
