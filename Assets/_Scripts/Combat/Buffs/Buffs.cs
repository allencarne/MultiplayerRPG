using Unity.Netcode;

public class Buffs : NetworkBehaviour
{
    // Might, Haste, Swiftness, Alacrity and Protection moved to the StatusEffectController
    // (phases 2 and 3). Regeneration, Replenishment and Resurgence moved in phase 4: their fields
    // go with the cleanup, once RegenerationEffect, SecondWind and CombatStateRegenerationEffect
    // are deleted. Phase, Immune and Immoveable move in phase 5.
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