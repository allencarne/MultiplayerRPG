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
    Endurance   // Bleed (damage) is added later; only ever add values at the end
}
