using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>ONE-TIME TOOL PART. The Chat Bubble Tool's button.</summary>
[CustomEditor(typeof(ChatBubbleTool))]
public class ChatBubbleToolEditor : Editor
{
    private const string Title = "Chat Bubble Tool";

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Commit first. Press the button, check the bubble in Play Mode, then delete this asset and the ChatBubbleTool folder.", MessageType.Info);
        if (GUILayout.Button("Build chat bubble and setting")) EditorApplication.delayCall += Run;
    }

    // Runs after the Inspector finishes drawing: opening and saving prefabs mid-GUI breaks the layout.
    private void Run()
    {
        List<string> report = new List<string>();
        UIThemeSettings settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (settings == null || settings.DefaultTheme == null) report.Add("FAILED: the UI theme settings weren't found. Build the UI kit first.");
        else
        {
            SerializedFieldWriter writer = new SerializedFieldWriter();
            UIKitElements kit = new UIKitElements(settings, settings.DefaultTheme, writer);
            string missing = kit.FindMissingKitPrefab(UIKitPrefabFactory.TextSmallName);
            if (!string.IsNullOrEmpty(missing)) report.Add($"FAILED: the kit prefab {missing} is missing. Rebuild the UI kit first.");
            else new ChatBubbleBuilder(kit, writer, report).Run();
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(Title, string.Join("\n", report), "OK");
    }
}
