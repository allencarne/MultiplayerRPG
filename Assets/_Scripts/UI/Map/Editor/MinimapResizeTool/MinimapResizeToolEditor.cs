using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MinimapResizeTool))]
public class MinimapResizeToolEditor : Editor
{
    private const float ButtonHeight = 24f;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Adds a corner resize grip to the desktop HUD's minimap in Prefab_Player, then a side bar button that resets its size.\n" +
            "Commit first. Afterwards, check the grip in Play Mode, then delete this tool's folder and asset.",
            MessageType.Info);

        DrawDefaultInspector();
        MinimapResizeTool tool = (MinimapResizeTool)target;

        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Add Minimap Resize Grip", GUILayout.Height(ButtonHeight)))
        {
            EditorApplication.delayCall += () => { tool.Apply(); Repaint(); };
        }
        if (GUILayout.Button("Add Reset Size Button", GUILayout.Height(ButtonHeight)))
        {
            EditorApplication.delayCall += () => { tool.AddResetButton(); Repaint(); };
        }

        if (!string.IsNullOrEmpty(tool.LastReport)) EditorGUILayout.HelpBox(tool.LastReport, MessageType.None);
    }
}
