using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>ONE-TIME TOOL PART. The Experience Bar Tool's button.</summary>
[CustomEditor(typeof(ExperienceBarTool))]
public class ExperienceBarToolEditor : Editor
{
    private const string Title = "Experience Bar Tool";

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Commit first. Press the button, gain experience in Play Mode (F3/F4/F5) to check the bar, then delete this asset and the ExperienceBarTool folder.", MessageType.Info);
        if (GUILayout.Button("Build the experience bars")) EditorApplication.delayCall += Run;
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
            new ExperienceBarBuilder(kit, writer, settings, report).Run();
        }
        EditorUtility.DisplayDialog(Title, string.Join("\n", report), "OK");
    }
}
