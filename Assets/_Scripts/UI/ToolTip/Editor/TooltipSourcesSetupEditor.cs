using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TooltipSourcesSetup))]
public class TooltipSourcesSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Moves the attribute rows, map markers and HUD menu buttons in the Player prefab onto the " +
            "shared tooltip. Commit first. After checking it in Play Mode, delete this tool's Editor folder and this asset.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs it after this Inspector finishes drawing, as the UI Kit Builder does.
        if (GUILayout.Button("Move Rows, Maps And Menu Buttons To The New Tooltip", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((TooltipSourcesSetup)target).Run;
        }
    }
}
