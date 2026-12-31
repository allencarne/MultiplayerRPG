/// <summary>What a set of upgrade steps costs, and which material (by its place in the material list).</summary>
public readonly struct UpgradeCost
{
    public UpgradeCost(int coins, int materials, int materialIndex)
    {
        Coins = coins;
        Materials = materials;
        MaterialIndex = materialIndex;
    }

    public int Coins { get; }
    public int Materials { get; }
    public int MaterialIndex { get; }
}
