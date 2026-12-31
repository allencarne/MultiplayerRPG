/// <summary>What the player can do with an item in their bags. Flags, so several can be offered at once.</summary>
[System.Flags]
public enum ItemActions
{
    None = 0,
    Use = 1 << 0,
    Split = 1 << 1,
    Drop = 1 << 2,
    Sell = 1 << 3,
    Upgrade = 1 << 4,
}
