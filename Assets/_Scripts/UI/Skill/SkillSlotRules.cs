/// <summary>
/// Picks a skill bar slot's state from its facts. The same checks the player's state machine makes
/// before casting (level, status effects, mana, cooldown), so the bar never shows Ready for a skill
/// that won't fire.
/// </summary>
public class SkillSlotRules
{
    public SkillSlotState Evaluate(SkillSlotFacts facts)
    {
        if (facts.PlayerLevel < facts.UnlockLevel) return SkillSlotState.Locked;
        if (!facts.HasSkill) return SkillSlotState.Empty;
        if (IsBlocked(facts)) return SkillSlotState.Unavailable;
        if (facts.ManaCost > 0f && facts.CurrentMana < facts.ManaCost) return SkillSlotState.NoMana;
        if (facts.CooldownRemaining > 0f) return SkillSlotState.Cooldown;
        return SkillSlotState.Ready;
    }

    /// <summary>Whether the cooldown sweep and number show: any recharging slot that has a skill.</summary>
    public bool ShowsCooldown(SkillSlotState state, float cooldownRemaining)
    {
        return cooldownRemaining > 0f && state != SkillSlotState.Locked && state != SkillSlotState.Empty;
    }

    // Silence stops skills but not the basic attack; Disarm is the other way round. Stun stops both.
    private bool IsBlocked(SkillSlotFacts facts)
    {
        if (facts.IsDead) return true;
        return facts.IsBasic ? !facts.CanAttack : !facts.CanCast;
    }
}
