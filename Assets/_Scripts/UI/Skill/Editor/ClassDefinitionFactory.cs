using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time. Makes a ClassDefinition per class and the ClassCatalog listing them. Skills and
/// passives are copied from the old ClassSkillSet assets, with the old fixed unlock levels.
/// Existing definitions are kept, so edits made since a first run survive.
/// </summary>
public class ClassDefinitionFactory
{
    public const string Folder = "Assets/ScriptableObjects/Character Data/Classes";
    public const string CatalogPath = Folder + "/SO_ClassCatalog.asset";
    private const int ClassLevel = 10;

    private readonly SerializedFieldWriter writer;

    public ClassDefinitionFactory(SerializedFieldWriter writer)
    {
        this.writer = writer;
    }

    /// <param name="getLegacySet">The old skill set for a class, or null.</param>
    /// <param name="classIcons">Indexed by PlayerClass, as in the Attribute panel. May be empty.</param>
    public ClassCatalog CreateOrLoad(System.Func<PlayerStats.PlayerClass, ClassSkillSet> getLegacySet, Sprite[] classIcons, StringBuilder report)
    {
        EnsureFolder();
        List<ClassDefinition> definitions = new List<ClassDefinition>();
        foreach (PlayerStats.PlayerClass playerClass in System.Enum.GetValues(typeof(PlayerStats.PlayerClass)))
        {
            definitions.Add(CreateOrLoadClass(playerClass, getLegacySet(playerClass), GetIcon(classIcons, playerClass), report));
        }

        ClassCatalog catalog = AssetDatabase.LoadAssetAtPath<ClassCatalog>(CatalogPath);
        if (catalog != null)
        {
            report.AppendLine($"Kept {CatalogPath}.");
            return catalog;
        }

        catalog = ScriptableObject.CreateInstance<ClassCatalog>();
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        SerializedObject fields = new SerializedObject(catalog);
        writer.SetObjectArray(fields, "classes", definitions.ToArray());
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
        report.AppendLine($"Made {CatalogPath} with {definitions.Count} classes.");
        return catalog;
    }

    private ClassDefinition CreateOrLoadClass(PlayerStats.PlayerClass playerClass, ClassSkillSet legacy, Sprite icon, StringBuilder report)
    {
        string path = $"{Folder}/SO_Class_{playerClass}.asset";
        ClassDefinition existing = AssetDatabase.LoadAssetAtPath<ClassDefinition>(path);
        if (existing != null)
        {
            report.AppendLine($"Kept {path}.");
            return existing;
        }

        ClassDefinition definition = ScriptableObject.CreateInstance<ClassDefinition>();
        AssetDatabase.CreateAsset(definition, path);
        SerializedObject fields = new SerializedObject(definition);
        bool isBeginner = playerClass == PlayerStats.PlayerClass.Beginner;

        writer.SetEnum(fields, "playerClass", (int)playerClass);
        writer.SetString(fields, "displayName", playerClass.ToString());
        writer.SetString(fields, "description", GetDescription(playerClass));
        writer.SetObject(fields, "icon", icon);
        writer.SetInt(fields, "minLevel", isBeginner ? 1 : ClassLevel);
        writer.SetInt(fields, "nextClassLevel", isBeginner ? ClassLevel : 0);
        if (legacy != null)
        {
            WriteSkills(fields.FindProperty("skillSlots"), legacy);
            WriteTalents(fields.FindProperty("talents"), legacy);
        }
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(definition);

        report.AppendLine(legacy != null
            ? $"Made {path} from {legacy.name}."
            : $"Made {path} (no old skill set, so its skills and talents are empty: fill them in).");
        return definition;
    }

    private void WriteSkills(SerializedProperty slots, ClassSkillSet legacy)
    {
        List<(ActiveSkillData.SkillType slot, ActiveSkillData[] skills, int level)> entries = new List<(ActiveSkillData.SkillType, ActiveSkillData[], int)>
        {
            (ActiveSkillData.SkillType.Basic, legacy.basicAbilities, legacy.basicReq),
            (ActiveSkillData.SkillType.Offensive, legacy.offensiveAbilities, legacy.offensiveReq),
            (ActiveSkillData.SkillType.Mobility, legacy.mobilityAbilities, legacy.mobilityReq),
            (ActiveSkillData.SkillType.Defensive, legacy.defensiveAbilities, legacy.defensiveReq),
            (ActiveSkillData.SkillType.Utility, legacy.utilityAbilities, legacy.utilityReq),
            (ActiveSkillData.SkillType.Ultimate, legacy.ultimateAbilities, legacy.ultimateReq),
        };
        entries.RemoveAll(entry => entry.skills == null || entry.skills.Length == 0);

        slots.arraySize = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            SerializedProperty slot = slots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("slot").enumValueIndex = (int)entries[i].slot;
            WriteOptions(slot.FindPropertyRelative("options"), "skill", entries[i].skills, entries[i].level);
        }
    }

    private void WriteTalents(SerializedProperty talents, ClassSkillSet legacy)
    {
        List<(PassiveSkillData[] passives, int level)> entries = new List<(PassiveSkillData[], int)>
        {
            (legacy.firstPassive, legacy.passive1Req),
            (legacy.secondPassive, legacy.passive2Req),
            (legacy.thirdPassive, legacy.passive3Req),
        };
        entries.RemoveAll(entry => entry.passives == null || entry.passives.Length == 0);

        talents.arraySize = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            WriteOptions(talents.GetArrayElementAtIndex(i).FindPropertyRelative("options"), "passive", entries[i].passives, entries[i].level);
        }
    }

    // Level 0 meant "from the start" in the old sets; levels now start at 1.
    private void WriteOptions(SerializedProperty options, string dataField, Object[] data, int level)
    {
        options.arraySize = data.Length;
        for (int i = 0; i < data.Length; i++)
        {
            SerializedProperty option = options.GetArrayElementAtIndex(i);
            option.FindPropertyRelative(dataField).objectReferenceValue = data[i];
            option.FindPropertyRelative("unlockLevel").intValue = Mathf.Max(1, level);
        }
    }

    private Sprite GetIcon(Sprite[] icons, PlayerStats.PlayerClass playerClass)
    {
        int index = (int)playerClass;
        return icons != null && index < icons.Length ? icons[index] : null;
    }

    // Starting text only: edit it on the assets.
    private string GetDescription(PlayerStats.PlayerClass playerClass) => playerClass switch
    {
        PlayerStats.PlayerClass.Beginner => "Every adventurer starts here. Learn the basics, then choose your path at level 10.",
        PlayerStats.PlayerClass.Warrior => "A frontline fighter who shrugs off hits and punishes anyone who gets close.",
        PlayerStats.PlayerClass.Magician => "Bends the elements from range. Fragile, but devastating when left alone.",
        PlayerStats.PlayerClass.Archer => "Strikes from afar with precision. Rewards keeping your distance.",
        PlayerStats.PlayerClass.Rogue => "Fast and slippery. Bursts down a target, then vanishes.",
        _ => string.Empty,
    };

    private void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(Folder)) return;
        string[] parts = Folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
