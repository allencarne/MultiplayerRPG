using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time. Adds PlayerSkillLoadout to the player prefab and points every script that reads the
/// player's skills at it, then removes the old ClassSkillSelector.
/// </summary>
public class PlayerSkillWiring
{
    private const string LoadoutField = "loadout";

    private readonly SerializedFieldWriter writer;

    public PlayerSkillWiring(SerializedFieldWriter writer)
    {
        this.writer = writer;
    }

    /// <returns>The loadout, or null if the root is missing PlayerStats or PlayerStateMachine.</returns>
    public PlayerSkillLoadout AddLoadout(GameObject root, ClassCatalog catalog, StringBuilder report)
    {
        PlayerStats stats = root.GetComponent<PlayerStats>();
        PlayerStateMachine stateMachine = root.GetComponent<PlayerStateMachine>();
        if (stats == null || stateMachine == null)
        {
            report.AppendLine($"FAILED: {root.name} has no PlayerStats or PlayerStateMachine on its root.");
            return null;
        }

        bool isNew = !root.TryGetComponent(out PlayerSkillLoadout loadout);
        if (isNew) loadout = root.AddComponent<PlayerSkillLoadout>();

        SerializedObject fields = new SerializedObject(loadout);
        writer.SetObject(fields, "classCatalog", catalog);
        writer.SetObject(fields, "stats", stats);
        writer.SetObject(fields, "stateMachine", stateMachine);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine(isNew ? "Added PlayerSkillLoadout to the player root." : "Updated the player's PlayerSkillLoadout.");
        return loadout;
    }

    public void WireLoadout(GameObject root, PlayerSkillLoadout loadout, StringBuilder report)
    {
        report.AppendLine($"Pointed {SetLoadout<PlayerStateMachine>(root, loadout)} PlayerStateMachine at the loadout.");
        report.AppendLine($"Pointed {SetLoadout<SkillBarUI>(root, loadout)} SkillBarUI at the loadout.");
        report.AppendLine($"Pointed {SetLoadout<SkillBarToolTip>(root, loadout)} SkillBarToolTip at the loadout.");
        report.AppendLine($"Pointed {SetLoadout<AttributeSkillButtons>(root, loadout)} AttributeSkillButtons at the loadout.");
    }

    public void RemoveSelectors(GameObject root, StringBuilder report)
    {
        ClassSkillSelector[] selectors = root.GetComponentsInChildren<ClassSkillSelector>(true);
        foreach (ClassSkillSelector selector in selectors) Object.DestroyImmediate(selector, true);
        report.AppendLine($"Removed {selectors.Length} ClassSkillSelector.");
    }

    /// <summary>Class icons from the Attribute panel, indexed by PlayerClass.</summary>
    public Sprite[] FindClassIcons(GameObject root, StringBuilder report)
    {
        AttributeUI attributes = root.GetComponentInChildren<AttributeUI>(true);
        SerializedProperty icons = attributes != null ? new SerializedObject(attributes).FindProperty("spr_ClassIcons") : null;
        if (icons == null || !icons.isArray)
        {
            report.AppendLine("No class icons found on AttributeUI: set each ClassDefinition's icon by hand.");
            return new Sprite[0];
        }

        Sprite[] result = new Sprite[icons.arraySize];
        for (int i = 0; i < result.Length; i++) result[i] = icons.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
        return result;
    }

    private int SetLoadout<T>(GameObject root, PlayerSkillLoadout loadout) where T : Component
    {
        int count = 0;
        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            SerializedObject fields = new SerializedObject(component);
            SerializedProperty property = fields.FindProperty(LoadoutField);
            if (property == null) continue;
            property.objectReferenceValue = loadout;
            fields.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            count++;
        }
        return count;
    }
}
