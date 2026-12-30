using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(InventoryPanelMigration))]
public class InventoryPanelMigrationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Commit to git first: it saves the player prefab and the two slot prefabs, and " +
            "Edit > Undo can't reverse that. Existing slots and buttons are moved and restyled, not replaced, " +
            "so their references and click listeners stay. Delete this asset and its scripts afterwards.",
            MessageType.Warning);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs after this Inspector finishes drawing; dialogs and asset edits
        // in the middle of OnInspectorGUI cause layout errors.
        if (GUILayout.Button("Migrate Inventory Panel", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((InventoryPanelMigration)target).Migrate;
        }
    }
}
