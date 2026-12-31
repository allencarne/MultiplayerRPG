using UnityEngine;

/// <summary>
/// The numbers behind upgrade prices, set in the Inspector. Each upgrade step costs
/// base + (tier x number of qualities) + current quality, in coins and in the tier's material.
/// </summary>
[System.Serializable]
public class UpgradeCostTable
{
    [Min(0)]
    [SerializeField] private int baseCoinCost = 5;
    [Min(0)]
    [SerializeField] private int baseMaterialCost = 3;
    [Tooltip("Equipment level requirements where a new price tier starts, lowest first. A level between two uses the lower one.")]
    [SerializeField] private int[] levelBreakpoints = { 1, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 75, 80 };
    [Tooltip("How many tiers share one material before the next material in the list takes over.")]
    [Min(1)]
    [SerializeField] private int tiersPerMaterial = 2;

    public UpgradeCostTable() { }

    /// <summary>For tests and tools.</summary>
    public UpgradeCostTable(int baseCoinCost, int baseMaterialCost, int[] levelBreakpoints, int tiersPerMaterial)
    {
        this.baseCoinCost = baseCoinCost;
        this.baseMaterialCost = baseMaterialCost;
        this.levelBreakpoints = levelBreakpoints;
        this.tiersPerMaterial = tiersPerMaterial;
    }

    public int BaseCoinCost => baseCoinCost;
    public int BaseMaterialCost => baseMaterialCost;
    public int[] LevelBreakpoints => levelBreakpoints;
    public int TiersPerMaterial => Mathf.Max(1, tiersPerMaterial);
}
