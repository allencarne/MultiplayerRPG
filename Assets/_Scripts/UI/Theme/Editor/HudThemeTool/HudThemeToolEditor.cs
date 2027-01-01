using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>ONE-TIME TOOL PART. The HUD Theme Tool's button.</summary>
[CustomEditor(typeof(HudThemeTool))]
public class HudThemeToolEditor : Editor
{
    private const string Title = "HUD Theme Tool";

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Commit first. Press the button, check both HUDs in Play Mode, then delete this asset and the HudThemeTool folder.", MessageType.Info);
        if (GUILayout.Button("Theme experience bar, menu bar and HUD buttons")) EditorApplication.delayCall += Run;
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
            new HudThemeBuilder(kit, writer, settings, report).Run();
        }
        EditorUtility.DisplayDialog(Title, string.Join("\n", report), "OK");
    }
}
