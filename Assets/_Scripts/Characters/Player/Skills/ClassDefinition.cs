using System;
using UnityEngine;

/// <summary>
/// Everything a class offers: its name, icon and description, its level range, the skills it offers
/// for each skill bar slot, and its talent line. The Skill panel, skill bar and server all read this,
/// so a class (or a future third class) is added by making one of these, not by changing code.
/// </summary>
/// <remarks>
/// Classes are swapped, not stacked: when a Beginner becomes a Warrior, only the Warrior definition
/// applies, so the Beginner talents are replaced.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/Character/Class Definition")]
public class ClassDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private PlayerStats.PlayerClass playerClass;
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;

    [Header("Progression")]
    [Tooltip("The class this one grows out of. Empty for Beginner. For future third classes, such as a Warrior's elements.")]
    [SerializeField] private ClassDefinition parentClass;
    [SerializeField, Min(1)] private int minLevel = 1;
    [Tooltip("The level at which the player picks their next class. 0 if there is no next class yet.")]
    [SerializeField, Min(0)] private int nextClassLevel;

    [Header("Skills")]
    [Tooltip("One entry per skill bar slot this class fills. A slot left out stays empty.")]
    [SerializeField] private SkillSlotDefinition[] skillSlots = new SkillSlotDefinition[0];

    [Header("Talents")]
    [Tooltip("Left to right. Alternate single talents (one option) and choices (three options).")]
    [SerializeField] private TalentNodeDefinition[] talents = new TalentNodeDefinition[0];

    private SkillTreeLayout layout;

    public PlayerStats.PlayerClass PlayerClass => playerClass;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? playerClass.ToString() : displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public ClassDefinition ParentClass => parentClass;
    public int MinLevel => minLevel;
    public int NextClassLevel => nextClassLevel;
    public TalentNodeDefinition[] Talents => talents ?? Array.Empty<TalentNodeDefinition>();

    /// <summary>The unlock levels as plain numbers, for the selection rules. Built once per run.</summary>
    public SkillTreeLayout Layout => layout ??= BuildLayout();

    public SkillOption[] GetSkillOptions(ActiveSkillData.SkillType slot)
    {
        foreach (SkillSlotDefinition definition in skillSlots)
        {
            if (definition != null && definition.Slot == slot) return definition.Options;
        }
        return Array.Empty<SkillOption>();
    }

    /// <returns>The skill, or null if the slot has no such option.</returns>
    public ActiveSkillData GetSkill(ActiveSkillData.SkillType slot, int option)
    {
        SkillOption[] options = GetSkillOptions(slot);
        return option >= 0 && option < options.Length ? options[option].Skill : null;
    }

    /// <returns>The passive, or null if the node has no such option.</returns>
    public PassiveSkillData GetTalent(int node, int option)
    {
        if (node < 0 || node >= Talents.Length || Talents[node] == null) return null;
        TalentOption[] options = Talents[node].Options;
        return option >= 0 && option < options.Length ? options[option].Passive : null;
    }

    // Edits in the Inspector must rebuild the cached layout.
    private void OnValidate() => layout = null;

    private SkillTreeLayout BuildLayout()
    {
        int[][] skills = new int[Enum.GetValues(typeof(ActiveSkillData.SkillType)).Length][];
        for (int slot = 0; slot < skills.Length; slot++)
        {
            skills[slot] = GetUnlockLevels(GetSkillOptions((ActiveSkillData.SkillType)slot));
        }

        int[][] talentLevels = new int[Talents.Length][];
        for (int node = 0; node < talentLevels.Length; node++)
        {
            talentLevels[node] = Talents[node] != null ? GetUnlockLevels(Talents[node].Options) : Array.Empty<int>();
        }
        return new SkillTreeLayout(skills, talentLevels);
    }

    private int[] GetUnlockLevels(SkillOption[] options)
    {
        int[] levels = new int[options.Length];
        for (int i = 0; i < options.Length; i++) levels[i] = options[i] != null ? options[i].UnlockLevel : int.MaxValue;
        return levels;
    }

    private int[] GetUnlockLevels(TalentOption[] options)
    {
        int[] levels = new int[options.Length];
        for (int i = 0; i < options.Length; i++) levels[i] = options[i] != null ? options[i].UnlockLevel : int.MaxValue;
        return levels;
    }
}
