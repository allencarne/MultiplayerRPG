using UnityEditor;
using UnityEngine;

/// <summary>Inspector button for the one-time LootLogMigration. Delete both once it has been run.</summary>
[CustomEditor(typeof(LootLogMigration))]
public class LootLogMigrationEditor : Editor
{
    private const float ButtonHeight = 28f;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. Updates Prefab_UI_LootItem and both loot logs on Prefab_Player, then reports what it did.\n" +
            "Safe to run twice. Delete this tool once Play Mode looks right.",
            MessageType.Info);
        DrawDefaultInspector();
        if (GUILayout.Button("Run Loot Log Migration", GUILayout.Height(ButtonHeight)))
        {
            // After the Inspector finishes drawing: loading prefabs mid-GUI causes layout errors.
            LootLogMigration migration = (LootLogMigration)target;
            EditorApplication.delayCall += migration.Run;
        }
    }
}
