using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>ONE-TIME TOOL PART. The Notification Tool's button.</summary>
[CustomEditor(typeof(NotificationTool))]
public class NotificationToolEditor : Editor
{
    private const string Title = "Notification Tool";

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Commit first. Press the button, then check the badges and callouts in Play Mode (F5 gains enough EXP to level up). If the notifications are already built, the button only brings the badges up to date. Afterwards delete this asset and the NotificationTool folder.", MessageType.Info);
        if (GUILayout.Button("Build the notifications")) EditorApplication.delayCall += Run;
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
            NotificationChannelFactory channels = new NotificationChannelFactory(writer, report);
            channels.CreateAll();
            new NotificationHudBuilder(kit, writer, settings, channels, report).Run();
        }
        EditorUtility.DisplayDialog(Title, string.Join("\n", report), "OK");
    }
}
