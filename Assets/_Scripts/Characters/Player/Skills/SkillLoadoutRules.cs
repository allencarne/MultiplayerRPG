/// <summary>
/// The rules for picking skills and talents. The server uses them to check every request, and the
/// Skill panel uses the same rules to show what can be picked, so the two never disagree.
/// </summary>
public class SkillLoadoutRules
{
    public bool IsSkillUnlocked(SkillTreeLayout layout, int slot, int option, int level)
    {
        return option >= 0 && option < layout.GetSkillOptionCount(slot) && level >= layout.GetSkillUnlockLevel(slot, option);
    }

    public bool IsTalentUnlocked(SkillTreeLayout layout, int node, int option, int level)
    {
        return option >= 0 && option < layout.GetTalentOptionCount(node) && level >= layout.GetTalentUnlockLevel(node, option);
    }

    public bool CanChooseSkill(SkillTreeLayout layout, int slot, int option, int level, bool isInCombat, out string reason)
    {
        if (option < 0 || option >= layout.GetSkillOptionCount(slot)) return Refuse("That skill doesn't exist.", out reason);
        return CanChoose(layout.GetSkillUnlockLevel(slot, option), level, isInCombat, out reason);
    }

    public bool CanChooseTalent(SkillTreeLayout layout, int node, int option, int level, bool isInCombat, out string reason)
    {
        if (option < 0 || option >= layout.GetTalentOptionCount(node)) return Refuse("That talent doesn't exist.", out reason);
        return CanChoose(layout.GetTalentUnlockLevel(node, option), level, isInCombat, out reason);
    }

    /// <summary>
    /// Turns saved or out-of-date picks into valid ones for this level: drops picks that don't exist
    /// or are still locked, and equips single skills and single talents once unlocked. Slots and
    /// nodes with a choice of options are left for the player to pick in the Skill panel.
    /// </summary>
    public SkillLoadout Sanitize(SkillTreeLayout layout, SkillLoadout saved, int level)
    {
        SkillLoadout result = new SkillLoadout(layout.SkillSlotCount, layout.TalentNodeCount);

        for (int slot = 0; slot < layout.SkillSlotCount; slot++)
        {
            int choice = saved != null ? saved.GetSkillChoice(slot) : SkillLoadout.None;
            if (!IsSkillUnlocked(layout, slot, choice, level)) choice = SkillLoadout.None;
            if (choice == SkillLoadout.None && IsSingleSkill(layout, slot) && IsSkillUnlocked(layout, slot, 0, level)) choice = 0;
            result.SetSkillChoice(slot, choice);
        }

        for (int node = 0; node < layout.TalentNodeCount; node++)
        {
            int choice = saved != null ? saved.GetTalentChoice(node) : SkillLoadout.None;
            if (!IsTalentUnlocked(layout, node, choice, level)) choice = SkillLoadout.None;
            if (choice == SkillLoadout.None && IsSingleTalent(layout, node) && IsTalentUnlocked(layout, node, 0, level)) choice = 0;
            result.SetTalentChoice(node, choice);
        }
        return result;
    }

    public bool IsSingleSkill(SkillTreeLayout layout, int slot) => layout.GetSkillOptionCount(slot) == 1;

    public bool IsSingleTalent(SkillTreeLayout layout, int node) => layout.GetTalentOptionCount(node) == 1;

    public bool IsTalentActive(SkillTreeLayout layout, SkillLoadout loadout, int node, int level)
    {
        return IsTalentUnlocked(layout, node, loadout.GetTalentChoice(node), level);
    }

    /// <summary>Unlocked talent choices the player hasn't made yet. Drives the glow and the HUD button.</summary>
    public int CountTalentChoicesToMake(SkillTreeLayout layout, SkillLoadout loadout, int level)
    {
        int count = 0;
        for (int node = 0; node < layout.TalentNodeCount; node++)
        {
            if (IsSingleTalent(layout, node) || loadout.GetTalentChoice(node) != SkillLoadout.None) continue;
            if (level >= layout.GetFirstTalentUnlockLevel(node)) count++;
        }
        return count;
    }

    /// <summary>Unlocked skill slots with a choice where nothing is equipped yet. Drives the glow and the HUD button.</summary>
    public int CountSkillChoicesToMake(SkillTreeLayout layout, SkillLoadout loadout, int level)
    {
        int count = 0;
        for (int slot = 0; slot < layout.SkillSlotCount; slot++)
        {
            if (layout.GetSkillOptionCount(slot) < 2 || loadout.GetSkillChoice(slot) != SkillLoadout.None) continue;
            if (level >= layout.GetFirstSkillUnlockLevel(slot)) count++;
        }
        return count;
    }

    /// <returns>True if anything unlocked after seenLevel, up to and including level.</returns>
    public bool HasNewUnlocks(SkillTreeLayout layout, int seenLevel, int level)
    {
        for (int slot = 0; slot < layout.SkillSlotCount; slot++)
        {
            for (int option = 0; option < layout.GetSkillOptionCount(slot); option++)
            {
                if (IsNew(layout.GetSkillUnlockLevel(slot, option), seenLevel, level)) return true;
            }
        }
        for (int node = 0; node < layout.TalentNodeCount; node++)
        {
            for (int option = 0; option < layout.GetTalentOptionCount(node); option++)
            {
                if (IsNew(layout.GetTalentUnlockLevel(node, option), seenLevel, level)) return true;
            }
        }
        return false;
    }

    public bool IsNew(int unlockLevel, int seenLevel, int level) => unlockLevel > seenLevel && unlockLevel <= level;

    private bool CanChoose(int unlockLevel, int level, bool isInCombat, out string reason)
    {
        if (level < unlockLevel) return Refuse($"Unlocks at level {unlockLevel}.", out reason);
        if (isInCombat) return Refuse("Can't change skills during combat.", out reason);
        reason = null;
        return true;
    }

    private bool Refuse(string message, out string reason)
    {
        reason = message;
        return false;
    }
}
