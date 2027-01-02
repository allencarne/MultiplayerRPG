using System;
using UnityEngine;

/// <summary>
/// Item colours for one theme: rarity (names, slot backgrounds, loot lights), quality (borders) and
/// how a new item compares to what's equipped.
/// </summary>
/// <remarks>Defaults are the values the old ItemRarityInfo and ItemQualityInfo assets held.</remarks>
[Serializable]
public class UIItemPalette
{
    [Header("Rarity")]
    [SerializeField] private Color common = new Color(0.741f, 0.741f, 0.741f);
    [SerializeField] private Color uncommon = new Color(0.773f, 0.882f, 0.647f);
    [SerializeField] private Color rare = new Color(0.506f, 0.831f, 0.980f);
    [SerializeField] private Color epic = new Color(0.624f, 0.659f, 0.855f);
    [SerializeField] private Color exotic = new Color(0.808f, 0.576f, 0.847f);
    [SerializeField] private Color mythic = new Color(0.965f, 0.600f, 0.533f);
    [SerializeField] private Color ascended = new Color(1f, 0.800f, 0.502f);
    [SerializeField] private Color legendary = new Color(1f, 0.961f, 0.616f);

    [Header("Quality (icon border)")]
    [Tooltip("Normal items show no border, so this is see-through by default.")]
    [SerializeField] private Color normal = new Color(1f, 1f, 1f, 0f);
    [SerializeField] private Color good = new Color(0.549f, 0.384f, 0.224f);
    [SerializeField] private Color great = new Color(0.820f, 0.820f, 0.820f);
    [SerializeField] private Color excellent = new Color(0.902f, 0.757f, 0.341f);

    [Header("Slots")]
    [Tooltip("An empty slot's background, where a filled slot shows its item's rarity.")]
    [SerializeField] private Color emptySlot = new Color(0.145f, 0.145f, 0.145f);

    [Header("Compared to equipped (level number, loot log)")]
    [SerializeField] private Color compareBetter = new Color(0.447f, 0.835f, 0.447f);
    [SerializeField] private Color compareWorse = new Color(0.431f, 0.431f, 0.431f);
    [SerializeField] private Color compareSame = new Color(0.718f, 0.718f, 0.718f);

    public Color EmptySlot => emptySlot;
    public Color CompareBetter => compareBetter;
    public Color CompareWorse => compareWorse;
    public Color CompareSame => compareSame;

    public Color GetRarityColor(ItemRarity rarity) => rarity switch
    {
        ItemRarity.Uncommon => uncommon,
        ItemRarity.Rare => rare,
        ItemRarity.Epic => epic,
        ItemRarity.Exotic => exotic,
        ItemRarity.Mythic => mythic,
        ItemRarity.Ascended => ascended,
        ItemRarity.Legendary => legendary,
        _ => common
    };

    public Color GetQualityColor(ItemQuality quality) => quality switch
    {
        ItemQuality.Good => good,
        ItemQuality.Great => great,
        ItemQuality.Excellent => excellent,
        _ => normal
    };
}
