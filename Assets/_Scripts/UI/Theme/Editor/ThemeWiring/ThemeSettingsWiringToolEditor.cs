using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ThemeSettingsWiringTool))]
public class ThemeSettingsWiringToolEditor : Editor
{
    private const float ReportHeight = 320f;
    private const float ButtonHeight = 24f;

    private Vector2 reportScroll;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time: sets every empty themeSettings field (slots, bars, chat, map icons, menus...) to the " +
            "asset below, so colours come from the UI theme. Preview changes nothing.\n" +
            "Delete the ThemeWiring folder once it has run.",
            MessageType.Info);

        DrawDefaultInspector();
        ThemeSettingsWiringTool tool = (ThemeSettingsWiringTool)target;
        EditorGUILayout.Space();

        // delayCall runs the work after the Inspector finishes drawing; opening scenes
        // in the middle of OnInspectorGUI causes layout errors.
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Preview", GUILayout.Height(ButtonHeight)))
                EditorApplication.delayCall += () => { tool.Preview(); Repaint(); };
            if (GUILayout.Button("Apply", GUILayout.Height(ButtonHeight)))
                EditorApplication.delayCall += () => { tool.Apply(); Repaint(); };
        }
        DrawReport(tool.LastReport);
    }

    private void DrawReport(string report)
    {
        if (string.IsNullOrEmpty(report)) return;

        EditorGUILayout.LabelField("Last report", EditorStyles.boldLabel);
        reportScroll = EditorGUILayout.BeginScrollView(reportScroll, GUILayout.Height(ReportHeight));
        float width = EditorGUIUtility.currentViewWidth - 40f;
        float height = EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(report), width);
        EditorGUILayout.SelectableLabel(report, EditorStyles.wordWrappedLabel, GUILayout.Height(height));
        EditorGUILayout.EndScrollView();
    }
}
