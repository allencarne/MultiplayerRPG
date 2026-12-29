using Unity.Netcode;

public class Buffs : NetworkBehaviour
{
    // Stat buffs (phases 2-3) and Regeneration, Replenishment and Resurgence (phase 4) moved to
    // the StatusEffectController. Phase, Immune and Immoveable move in phase 5.
    public Buff_Phase phase;
    public Buff_Immune immune;
    public Buff_Immoveable immoveable;

    public void PurgeAllDebuffs()
    {
        immoveable?.PurgeImmovable();
        immune?.PurgeImmune();
        phase?.PurgePhase();
    }
}
