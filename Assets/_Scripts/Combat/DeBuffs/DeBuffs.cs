using Unity.Netcode;

public class DeBuffs : NetworkBehaviour
{
    // Slow, Weakness, Impede, Vulnerability and Exhaust moved to the StatusEffectController in phase 2.
    // Bleed moves in phase 4 (periodic effects).
    public Debuff_Bleed bleed;

    public void CleanseAllDebuffs()
    {
        bleed?.CleanseBleed();
    }
}
