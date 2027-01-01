using System;
using UnityEngine;

/// <summary>Sizes the one-time Skill Bar Tool uses for the key labels it builds.</summary>
[Serializable]
public class SkillBarBuildSettings
{
    [Tooltip("The key cap under each desktop slot, in UI pixels.")]
    [SerializeField] private Vector2 keyCapSize = new Vector2(12f, 10f);
    [Tooltip("How far the key cap's centre sits above the slot's bottom edge. 0 = half hangs below.")]
    [SerializeField] private float keyCapLift = 1f;
    [Tooltip("Font size of the key glyph. The glyph sprites scale with it.")]
    [SerializeField, Min(1f)] private float glyphFontSize = 9f;

    public Vector2 KeyCapSize => keyCapSize;
    public float KeyCapLift => keyCapLift;
    public float GlyphFontSize => glyphFontSize;
}
