using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SkillPanelMigration))]
public class SkillPanelMigrationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. This makes the ClassDefinition assets and frame sprites, adds PlayerSkillLoadout to the " +
            "player prefab and wires it, removes ClassSkillSelector, and rebuilds the Skill Panel. The old panel's " +
            "children are kept under a disabled 'Legacy UI' object.",
            MessageType.Info);
        DrawDefaultInspector();

        SkillPanelMigration migration = (SkillPanelMigration)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Migrate Skill Panel", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { migration.Run(); Repaint(); };
        }
    }
}
