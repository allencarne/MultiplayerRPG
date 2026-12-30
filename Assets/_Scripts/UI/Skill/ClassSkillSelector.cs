using UnityEngine;

/// <summary>
/// Legacy. Only holds the old per-class skill sets so the Skill Panel migration tool can turn them
/// into ClassDefinition assets. The tool removes this component; delete this script, ClassSkillSet
/// and the old SO_ClassSkillSet assets after the migration.
/// </summary>
public class ClassSkillSelector : MonoBehaviour
{
    [Header("Skills")]
    [SerializeField] private ClassSkillSet beginnerSet;
    [SerializeField] private ClassSkillSet warriorSet;
    [SerializeField] private ClassSkillSet magicianSet;
    [SerializeField] private ClassSkillSet archerSet;
    [SerializeField] private ClassSkillSet rogueSet;

    public ClassSkillSet GetSet(PlayerStats.PlayerClass playerClass) => playerClass switch
    {
        PlayerStats.PlayerClass.Beginner => beginnerSet,
        PlayerStats.PlayerClass.Warrior => warriorSet,
        PlayerStats.PlayerClass.Magician => magicianSet,
        PlayerStats.PlayerClass.Archer => archerSet,
        PlayerStats.PlayerClass.Rogue => rogueSet,
        _ => null
    };
}
