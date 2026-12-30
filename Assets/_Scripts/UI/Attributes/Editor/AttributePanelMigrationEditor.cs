using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AttributePanelMigration))]
public class AttributePanelMigrationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Commit to git first: it creates stat assets and saves the player prefab, and " +
            "Edit > Undo can't reverse that. Delete this asset and the Attributes/Editor folder afterwards.",
            MessageType.Warning);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs after this Inspector finishes drawing; dialogs and asset edits
        // in the middle of OnInspectorGUI cause layout errors.
        if (GUILayout.Button("Migrate Attribute Panel", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((AttributePanelMigration)target).Migrate;
        }
    }
}
