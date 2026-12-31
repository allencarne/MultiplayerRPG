using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DataTooltipSetup))]
public class DataTooltipSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Adds a DataTooltipSource to 'PlayerUI/Tooltip Layer' in the Player prefab and points " +
            "Player at it, so every Player.ShowToolTip call uses the new tooltip. Commit first. After checking it in " +
            "Play Mode, delete this tool's Editor folder and this asset.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs it after this Inspector finishes drawing, as the UI Kit Builder does.
        if (GUILayout.Button("Switch Player To The New Tooltip", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((DataTooltipSetup)target).Run;
        }
    }
}
