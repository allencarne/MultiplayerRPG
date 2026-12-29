// Unity saves enums as numbers in assets: only ever add new values at the end.

public enum StatusCategory
{
    Buff,
    Debuff,
    CrowdControl,
    Hidden      // never shown in the icon bar (internal markers, "recently stunned", etc.)
}

public enum StackingRule
{
    Intensity,  // Each stack has its own timer; strength = stack count. Might, Bleed, Vulnerability.
    Duration,   // One stack; new applications add time, up to Max Duration. Swiftness, Regeneration.
    Refresh     // One stack; keeps whichever timer is longer, never adds. Stun, Immobilize.
}

public enum StatusModifierMode
{
    Flat,           // +value per stack
    Percent,        // +value (0.1 = 10%) per stack, multiplies base + gear. Ignored by Armor and Health.
    PercentOfBase   // +value × base stat per stack, as a flat bonus. Works on every stat.
}

public enum PeriodicResource
{
    Health,
    Mana,
    Endurance,
    Damage      // Bleed: damage per second instead of a gain. Only ever add values at the end.
}

// What an effect does to its character's control. Several can be picked in the Inspector.
[System.Flags]
public enum StatusControl
{
    None = 0,
    Stunned = 1 << 0,       // Stun, Incapacitate: no moving, casting or attacking; enters Stagger
    Immobilized = 1 << 1,   // can't move
    Silenced = 1 << 2,      // no skills except basic attacks
    Disarmed = 1 << 3,      // no basic attacks
    Immune = 1 << 4,        // takes no damage
    Immoveable = 1 << 5,    // blocks effects that list it under Blocked By, and displacement
    Phasing = 1 << 6,       // passes through walls (WallPhasing)
    Airborne = 1 << 7       // Knock Up: lifts the sprites (AirborneVisual). Pair it with Stunned.
}
