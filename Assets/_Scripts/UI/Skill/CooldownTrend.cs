/// <summary>Whether buffs and debuffs are changing how fast cooldowns recharge right now.</summary>
public enum CooldownTrend
{
    Normal,     // No effect, or alacrity and impede cancel out.
    Boosted,    // Alacrity (or any Recharge buff) outweighs the debuffs.
    Slowed      // Impede (or any Recharge debuff) outweighs the buffs.
}
