using Unity.Netcode;

public class Buffs : NetworkBehaviour
{
    // Might, Haste, Swiftness, Alacrity and Protection moved to the StatusEffectController
    // (phases 2 and 3). The rest move in phases 4 and 5.
    public Buff_Phase phase;
    public Buff_Immune immune;
    public Buff_Immoveable immoveable;
    public Buff_Regeneration regeneration;
    public Buff_Replenishment replenishment;
    public Buff_Resurgence resurgence;

    public void PurgeAllDebuffs()
    {
        immoveable?.PurgeImmovable();
        immune?.PurgeImmune();
        phase?.PurgePhase();
        regeneration?.PurgeBuff();
        replenishment?.PurgeBuff();
        resurgence?.PurgeBuff();
    }
}