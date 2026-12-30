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

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Rebuild deletes the Skill Panel's Window and builds it again with the current layout. " +
            "Anything changed by hand inside the Window is lost; the Legacy UI object is kept.", MessageType.None);
        if (GUILayout.Button("Rebuild Panel Layout", GUILayout.Height(24f)))
        {
            EditorApplication.delayCall += () => { migration.RebuildPanel(); Repaint(); };
        }
    }
}
