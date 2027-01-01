/// <summary>
/// What a skill bar slot looks like right now. Listed from most to least important: a slot shows the
/// first that applies. A running cooldown is drawn on top of Unavailable and NoMana too, so the player
/// still sees how long is left.
/// </summary>
public enum SkillSlotState
{
    Locked,         // Below the level that unlocks this slot: lock and "Lv 12".
    Empty,          // Unlocked, but no skill picked for it.
    Unavailable,    // Dead, stunned, or silenced (disarmed for the basic attack).
    NoMana,         // Not enough mana to cast.
    Cooldown,       // Recharging.
    Ready
}
