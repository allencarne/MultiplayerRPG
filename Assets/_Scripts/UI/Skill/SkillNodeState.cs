/// <summary>How one skill or talent option looks in the Skill panel.</summary>
public enum SkillNodeState
{
    /// <summary>Above the player's level.</summary>
    Locked,
    /// <summary>An unlocked skill or talent choice with nothing picked yet. Glows: the player should pick.</summary>
    Available,
    /// <summary>Unlocked since the player last looked, and not equipped. Glows until the panel is closed.</summary>
    New,
    /// <summary>Equipped skill, chosen talent, or an unlocked single talent.</summary>
    Equipped,
    /// <summary>Unlocked but another option in the same slot or node is picked. Click to swap.</summary>
    Unequipped,
    /// <summary>Another class's tab: shown for reading only.</summary>
    Preview,
}
