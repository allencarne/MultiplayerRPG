using UnityEditor;
using UnityEngine;

/// <summary>Inspector button for the one-time MobileHudMigration. Delete both once it has been run.</summary>
[CustomEditor(typeof(MobileHudMigration))]
public class MobileHudMigrationEditor : Editor
{
    private const float ButtonHeight = 28f;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. Re-lays out the mobile HUD (___HUD_M) on Prefab_Player: round skill buttons, Roll/Interact/Pickup " +
            "icons, no zoom buttons, new positions and sizes. Desktop HUD untouched.\n" +
            "Round buttons and icons are skipped if already done; positions are re-applied each run. Delete this tool once Play Mode looks right.",
            MessageType.Info);
        DrawDefaultInspector();
        if (GUILayout.Button("Run Mobile HUD Migration", GUILayout.Height(ButtonHeight)))
        {
            // After the Inspector finishes drawing: loading prefabs mid-GUI causes layout errors.
            MobileHudMigration migration = (MobileHudMigration)target;
            EditorApplication.delayCall += migration.Run;
        }
    }
}
