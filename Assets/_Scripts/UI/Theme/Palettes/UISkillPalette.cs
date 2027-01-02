using System;
using UnityEngine;

/// <summary>Skill colours for one theme: the skill bar's slots and the skill tree's node icons.</summary>
/// <remarks>Defaults are the values SkillBarUI's style had on the player prefab.</remarks>
[Serializable]
public class UISkillPalette
{
    [Header("Skill bar icon")]
    [SerializeField] private Color readyIcon = Color.white;
    [Tooltip("The icon while locked or blocked, so the slot reads as out of reach.")]
    [SerializeField] private Color dimmedIcon = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("Skill bar overlays")]
    [SerializeField] private Color cooldownSweep = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color noManaTint = new Color(0.15f, 0.4f, 1f, 0.45f);
    [SerializeField] private Color unavailableTint = new Color(0.1f, 0.1f, 0.1f, 0.55f);
    [Tooltip("The quick flash when a cooldown ends.")]
    [SerializeField] private Color readyFlash = new Color(1f, 1f, 1f, 0.75f);
    [Tooltip("The flash when the key is pressed but the skill can't be used yet.")]
    [SerializeField] private Color refusedFlash = new Color(1f, 0.25f, 0.2f, 0.55f);

    [Header("Skill bar cooldown number")]
    [SerializeField] private Color cooldownText = Color.white;
    [Tooltip("While alacrity speeds up cooldowns. Matches the Recharge stat colour.")]
    [SerializeField] private Color boostedText = new Color(1f, 0.961f, 0.616f, 1f);
    [Tooltip("While impede slows cooldowns.")]
    [SerializeField] private Color slowedText = new Color(1f, 0.35f, 0.3f, 1f);

    [Header("Skill tree node icons")]
    [SerializeField] private Color treeLockedIcon = new Color(0.25f, 0.25f, 0.25f);
    [SerializeField] private Color treeUnequippedIcon = new Color(0.55f, 0.55f, 0.55f);
    [SerializeField] private Color treePreviewIcon = new Color(0.7f, 0.7f, 0.7f);
    [SerializeField] private Color treeEquippedIcon = Color.white;

    public Color ReadyIcon => readyIcon;
    public Color DimmedIcon => dimmedIcon;
    public Color CooldownSweep => cooldownSweep;
    public Color NoManaTint => noManaTint;
    public Color UnavailableTint => unavailableTint;
    public Color ReadyFlash => readyFlash;
    public Color RefusedFlash => refusedFlash;
    public Color TreeLockedIcon => treeLockedIcon;
    public Color TreeUnequippedIcon => treeUnequippedIcon;
    public Color TreePreviewIcon => treePreviewIcon;
    public Color TreeEquippedIcon => treeEquippedIcon;

    public Color CooldownTextFor(CooldownTrend trend) => trend switch
    {
        CooldownTrend.Boosted => boostedText,
        CooldownTrend.Slowed => slowedText,
        _ => cooldownText
    };
}
