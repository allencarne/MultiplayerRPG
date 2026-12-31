using System;
using UnityEngine;

/// <summary>
/// The upgrade rules, apart from UI and network code so they can be tested: each step raises an item's
/// quality by one and adds one budget point to a stat; what the steps cost; and whether they can go ahead.
/// </summary>
public class UpgradeRules
{
    private readonly UpgradeCostTable table;
    private readonly int qualityCount = Enum.GetValues(typeof(ItemQuality)).Length;

    public UpgradeRules(UpgradeCostTable table)
    {
        this.table = table ?? new UpgradeCostTable();
    }

    public int QualityCount => qualityCount;
    public int MaxQuality => qualityCount - 1;

    /// <summary>How many more steps an item of this quality can take.</summary>
    public int GetStepsLeft(ItemQuality quality) => Mathf.Max(0, MaxQuality - (int)quality);

    /// <summary>The price tier for a level: the last breakpoint at or below it (0 below the first).</summary>
    public int GetTier(int level)
    {
        int[] breakpoints = table.LevelBreakpoints;
        int tier = 0;
        if (breakpoints == null) return tier;
        for (int i = 0; i < breakpoints.Length; i++)
        {
            if (level >= breakpoints[i]) tier = i;
        }
        return tier;
    }

    public int GetMaterialIndex(int tier, int materialCount)
    {
        if (materialCount <= 0) return -1;
        return Mathf.Clamp(tier / table.TiersPerMaterial, 0, materialCount - 1);
    }

    /// <summary>The total for taking `steps` steps up from `quality`, each step priced at the quality it starts from.</summary>
    public UpgradeCost GetCost(int level, ItemQuality quality, int steps, int materialCount)
    {
        int tier = GetTier(level);
        int coins = 0;
        int materials = 0;
        int stepsToPrice = Mathf.Min(Mathf.Max(0, steps), GetStepsLeft(quality));
        for (int i = 0; i < stepsToPrice; i++)
        {
            int progression = tier * qualityCount + (int)quality + i;
            coins += table.BaseCoinCost + progression;
            materials += table.BaseMaterialCost + progression;
        }
        return new UpgradeCost(coins, materials, GetMaterialIndex(tier, materialCount));
    }

    public UpgradeRefusal Check(ItemQuality quality, int steps, UpgradeCost cost, float coins, int materialsOwned)
    {
        if (steps <= 0) return GetStepsLeft(quality) == 0 ? UpgradeRefusal.MaxQuality : UpgradeRefusal.NothingStaged;
        if (steps > GetStepsLeft(quality)) return UpgradeRefusal.MaxQuality;
        if (coins < cost.Coins) return UpgradeRefusal.NotEnoughCoins;
        if (materialsOwned < cost.Materials) return UpgradeRefusal.NotEnoughMaterials;
        return UpgradeRefusal.None;
    }

    public string GetMessage(UpgradeRefusal refusal, int materialsShort, string materialName)
    {
        return refusal switch
        {
            UpgradeRefusal.NoItem => "Drag a piece of equipment here to upgrade it.",
            UpgradeRefusal.NothingStaged => "Each upgrade raises quality one step and adds to one stat.",
            UpgradeRefusal.MaxQuality => "Already at max quality.",
            UpgradeRefusal.NotEnoughCoins => "Not enough coins.",
            UpgradeRefusal.NotEnoughMaterials => $"Need {materialsShort} more {materialName}.",
            UpgradeRefusal.ItemGone => "That item is no longer in your bags.",
            _ => string.Empty,
        };
    }

    public bool CanUpgrade(Item item) => item != null && (item.ItemCategory == ItemCategory.Equipment || item.ItemCategory == ItemCategory.Weapon);

    /// <summary>A stat value as it's shown: percentages as "12.5%", others as "12.5".</summary>
    public string FormatValue(ModType modType, float value)
    {
        return modType == ModType.Percent ? $"{value * 100f:0.##}%" : $"{value:0.##}";
    }
}
