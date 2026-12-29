using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ThemedTextMigrator))]
public class ThemedTextMigratorEditor : Editor
{
    private const float ReportHeight = 320f;
    private const float ButtonHeight = 24f;

    private Vector2 reportScroll;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Step 1 adds ThemedText to text using the old fonts. Size and color stay as they are.\n" +
            "Step 2 bakes the Default theme's font into that text, so the Editor matches the game and the " +
            "old fonts can be deleted. Run Step 2 again whenever you change the Default theme's fonts.\n" +
            "Preview changes nothing and lists what Apply would do.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        ThemedTextMigrator migrator = (ThemedTextMigrator)target;
        DrawStep("Step 1: Add ThemedText", migrator.PreviewAdd, migrator.ApplyAdd);
        DrawStep("Step 2: Bake Theme Fonts", migrator.PreviewBake, migrator.ApplyBake);
        DrawReport(migrator.LastReport);
    }

    // delayCall runs the work after the Inspector finishes drawing; opening scenes
    // in the middle of OnInspectorGUI causes layout errors.
    private void DrawStep(string label, Action preview, Action apply)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Preview", GUILayout.Height(ButtonHeight)))
            {
                EditorApplication.delayCall += () => { preview(); Repaint(); };
            }
            if (GUILayout.Button("Apply", GUILayout.Height(ButtonHeight)))
            {
                EditorApplication.delayCall += () => { apply(); Repaint(); };
            }
        }
        EditorGUILayout.Space();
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
