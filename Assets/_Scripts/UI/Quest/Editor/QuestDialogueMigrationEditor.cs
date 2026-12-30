using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(QuestDialogueMigration))]
public class QuestDialogueMigrationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. This rebuilds the Quest Info Panel and Dialogue Panel in the player prefab with the UI kit, " +
            "wires QuestInfoPanel, DialoguePanelUI and PlayerInteract, and keeps each panel's old children under a " +
            "disabled 'Legacy UI' object. Running it again on migrated panels rebuilds their windows in place.",
            MessageType.Info);
        DrawDefaultInspector();

        QuestDialogueMigration migration = (QuestDialogueMigration)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Migrate / Rebuild Quest and Dialogue Panels", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { migration.Run(); Repaint(); };
        }
    }
}
