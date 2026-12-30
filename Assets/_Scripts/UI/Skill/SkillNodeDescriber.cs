/// <summary>Writes the tooltip text for Skill panel nodes that aren't skills: the class emblem and empty slots.</summary>
public class SkillNodeDescriber
{
    public string GetClassBody(ClassDefinition definition, bool isOwnClass)
    {
        string range = definition.NextClassLevel > 0
            ? $"Levels {definition.MinLevel}-{definition.NextClassLevel}"
            : $"From level {definition.MinLevel}";
        string status = isOwnClass ? $"Your class - {range}" : $"Preview - {range}";
        return string.IsNullOrEmpty(definition.Description) ? status : $"{definition.Description}\n\n{status}";
    }

    public string GetEmptySlotTitle(string slotName) => $"No {slotName} skill";

    public string GetEmptySlotBody(ClassDefinition viewedClass, string slotName)
    {
        if (viewedClass != null && viewedClass.NextClassLevel > 0) return $"Comes with your next class at level {viewedClass.NextClassLevel}.";
        return $"This class has no {slotName} skill yet.";
    }
}
