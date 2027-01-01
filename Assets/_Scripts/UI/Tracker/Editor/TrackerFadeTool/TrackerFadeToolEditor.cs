using UnityEditor;
using UnityEngine;

/// <summary>ONE-TIME TOOL PART. The Tracker Fade Tool's button.</summary>
[CustomEditor(typeof(TrackerFadeTool))]
public class TrackerFadeToolEditor : Editor
{
    private const string Title = "Tracker Fade Tool";

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Commit first. Press the button once, check both HUDs in Play Mode, then delete this asset and the TrackerFadeTool folder.", MessageType.Info);
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (GUILayout.Button("Set up tracker fade and right alignment")) Run();
    }

    // Runs after the Inspector finishes drawing: opening and saving prefabs mid-GUI breaks the layout.
    private void Run()
    {
        TrackerFadeTool tool = (TrackerFadeTool)target;
        EditorApplication.delayCall += () =>
        {
            TrackerFadeRunner runner = new TrackerFadeRunner();
            runner.Run(tool);
            AssetDatabase.SaveAssets();
            string message = runner.Report.Count > 0 ? string.Join("\n", runner.Report) : "Nothing to do.";
            EditorUtility.DisplayDialog(Title, message, "OK");
        };
    }
}
