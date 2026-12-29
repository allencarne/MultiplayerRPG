using Unity.Netcode;

public class Buffs : NetworkBehaviour
{
    // Haste moved to the StatusEffectController in phase 2. These four stay until phase 3
    // because champion enemies hold them until death.
    public Buff_Might might;
    public Buff_Alacrity alacrity;
    public Buff_Protection protection;
    public Buff_Swiftness swiftness;

    public Buff_Phase phase;
    public Buff_Immune immune;
    public Buff_Immoveable immoveable;
    public Buff_Regeneration regeneration;
    public Buff_Replenishment replenishment;
    public Buff_Resurgence resurgence;

    public void PurgeAllDebuffs()
    {
        might?.PurgeMight();
        swiftness?.PurgeSwiftness();
        alacrity?.PurgeAlacrity();
        protection?.PurgeProtection();

        immoveable?.PurgeImmovable();
        immune?.PurgeImmune();
        phase?.PurgePhase();
        regeneration?.PurgeBuff();
        replenishment?.PurgeBuff();
        resurgence?.PurgeBuff();
    }
}