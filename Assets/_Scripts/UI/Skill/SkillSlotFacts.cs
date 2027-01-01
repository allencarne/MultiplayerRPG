/// <summary>
/// Everything a skill bar slot needs to know to pick its state, gathered by the view each time
/// something changes. A plain value so the rules can be tested without a player.
/// </summary>
public readonly struct SkillSlotFacts
{
    public bool HasSkill { get; }
    public int PlayerLevel { get; }
    public int UnlockLevel { get; }
    public bool IsBasic { get; }
    public bool IsDead { get; }
    public bool CanCast { get; }
    public bool CanAttack { get; }
    public float ManaCost { get; }
    public float CurrentMana { get; }
    public float CooldownRemaining { get; }

    public SkillSlotFacts(bool hasSkill, int playerLevel, int unlockLevel, bool isBasic, bool isDead,
        bool canCast, bool canAttack, float manaCost, float currentMana, float cooldownRemaining)
    {
        HasSkill = hasSkill;
        PlayerLevel = playerLevel;
        UnlockLevel = unlockLevel;
        IsBasic = isBasic;
        IsDead = isDead;
        CanCast = canCast;
        CanAttack = canAttack;
        ManaCost = manaCost;
        CurrentMana = currentMana;
        CooldownRemaining = cooldownRemaining;
    }
}
