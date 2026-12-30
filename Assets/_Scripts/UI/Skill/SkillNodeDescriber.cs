using System.Globalization;

/// <summary>Writes the Skill panel's info strip: a title, a short status, and a description.</summary>
public class SkillNodeDescriber
{
    public string GetStatus(SkillTreeNodeUI.NodeKind kind, SkillNodeState state, int unlockLevel, bool isSingleTalent)
    {
        bool isSkill = kind == SkillTreeNodeUI.NodeKind.Skill;
        return state switch
        {
            SkillNodeState.Locked => $"Unlocks at level {unlockLevel}",
            SkillNodeState.Available => "Pick one",
            SkillNodeState.New => isSkill ? "New! Click to equip" : "New! Click to swap",
            SkillNodeState.Equipped => isSkill ? "Equipped" : isSingleTalent ? "Always active" : "Chosen",
            SkillNodeState.Unequipped => isSkill ? "Click to equip" : "Click to swap",
            _ => $"Level {unlockLevel}",
        };
    }

    public string GetEmptySlotStatus(ClassDefinition viewedClass, string slotName)
    {
        if (viewedClass != null && viewedClass.NextClassLevel > 0) return $"Comes with your class at level {viewedClass.NextClassLevel}";
        return $"No {slotName} skill";
    }

    public string GetClassStatus(ClassDefinition definition, bool isOwnClass)
    {
        string range = definition.NextClassLevel > 0
            ? $"Levels {definition.MinLevel}-{definition.NextClassLevel}"
            : $"From level {definition.MinLevel}";
        return isOwnClass ? $"Your class - {range}" : $"Preview - {range}";
    }

    /// <summary>The skill's description, with its cooldown and mana cost in front when it has them.</summary>
    public string GetDescription(SkillData data)
    {
        if (data == null) return string.Empty;
        string costs = GetCosts(data);
        if (string.IsNullOrEmpty(costs)) return data.Description;
        return string.IsNullOrEmpty(data.Description) ? costs : $"{costs}\n{data.Description}";
    }

    private string GetCosts(SkillData data)
    {
        string cooldown = data.CoolDown > 0f ? $"{data.CoolDown.ToString("0.#", CultureInfo.InvariantCulture)}s cooldown" : null;
        string mana = data.ManaCost > 0f ? $"{data.ManaCost.ToString("0", CultureInfo.InvariantCulture)} mana" : null;
        if (cooldown != null && mana != null) return $"{cooldown} - {mana}";
        return cooldown ?? mana;
    }
}
