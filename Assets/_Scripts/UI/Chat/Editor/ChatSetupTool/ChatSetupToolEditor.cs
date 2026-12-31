using UnityEditor;
using UnityEngine;

/// <summary>ONE-TIME TOOL PART. The Chat Setup Tool's three buttons, one per step, run in order.</summary>
[CustomEditor(typeof(ChatSetupTool))]
public class ChatSetupToolEditor : Editor
{
    private const string Title = "Chat Setup Tool";

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Commit first. Run the buttons in order, check the result in Play Mode, then delete this asset and the ChatSetupTool folder.", MessageType.Info);
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (GUILayout.Button("5. Build mobile chat and minimap sizes")) Run(runner => runner.RunMobile());
        if (GUILayout.Button("6. Add the Chat tab to Settings")) Run(runner => runner.RunSettings((ChatSetupTool)target));
        if (GUILayout.Button("7. Hook up game messages")) Run(runner => runner.RunSystemMessages());
    }

    // Runs after the Inspector finishes drawing: opening and saving prefabs mid-GUI breaks the layout.
    private void Run(System.Action<ChatSetupRunner> step)
    {
        EditorApplication.delayCall += () =>
        {
            ChatSetupRunner runner = new ChatSetupRunner();
            step(runner);
            AssetDatabase.SaveAssets();
            string message = runner.Report.Count > 0 ? string.Join("\n", runner.Report) : "Nothing to do.";
            EditorUtility.DisplayDialog(Title, message, "OK");
        };
    }
}
