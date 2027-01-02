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
            "Commit first. Re-lays out the mobile HUD (___HUD_M) on Prefab_Player: round borderless skill buttons with placeholder " +
            "glyphs, Roll/Interact/Pickup icons, joystick base and knob, chat and loot log beside the minimap, controls drawn on top. " +
            "Also flips the mobile chat prefab's icon and adds a mirrored loot line variant. Desktop HUD untouched.\n" +
            "Safe to run again over the first version's result. Delete this tool once Play Mode looks right.",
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
