using System;
using UnityEngine;

/// <summary>
/// The sprites that give a Skill panel node its shape, such as the diamond used for talents. Sprites
/// left empty keep the node's own.
/// </summary>
[Serializable]
public class SkillNodeShape
{
    [Tooltip("The border with its filled inside, drawn behind the icon and tinted by state.")]
    [SerializeField] private Sprite frame;
    [Tooltip("Pulses around the node while it glows.")]
    [SerializeField] private Sprite glow;
    [Tooltip("The selection outline, shown while hovered or selected.")]
    [SerializeField] private Sprite outline;

    public SkillNodeShape(Sprite frame, Sprite glow, Sprite outline)
    {
        this.frame = frame;
        this.glow = glow;
        this.outline = outline;
    }

    public Sprite Frame => frame;
    public Sprite Glow => glow;
    public Sprite Outline => outline;
}
