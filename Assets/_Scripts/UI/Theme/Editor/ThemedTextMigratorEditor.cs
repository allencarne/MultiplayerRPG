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
            "Step 1 adds ThemedText to text using the old fonts (size and color stay as they are).\n" +
            "Step 2 bakes the Default theme's font into themed text, so the Editor matches the game.\n" +
            "Step 3 switches every remaining use of the old fonts to the replacement font, keeping outlines.\n" +
            "Step 4 checks nothing still uses the old fonts, then moves them to the Recycle Bin.\n" +
            "Preview changes nothing and lists what Apply would do.",
            MessageType.Info);

        DrawDefaultInspector();
        ThemedTextMigrator migrator = (ThemedTextMigrator)target;
        if (GUILayout.Button("Find Old Fonts")) EditorApplication.delayCall += migrator.FindOldFonts;
        EditorGUILayout.Space();

        DrawStep("Step 1: Add ThemedText", "Preview", migrator.PreviewAdd, "Apply", migrator.ApplyAdd);
        DrawStep("Step 2: Bake Theme Fonts", "Preview", migrator.PreviewBake, "Apply", migrator.ApplyBake);
        DrawStep("Step 3: Replace Old Fonts", "Preview", migrator.PreviewReplace, "Apply", migrator.ApplyReplace);
        DrawStep("Step 4: Remove Old Fonts", "Check References", migrator.CheckOldFontReferences,
            "Move To Recycle Bin", migrator.MoveOldFontsToTrash);
        DrawReport(migrator.LastReport);
    }

    // delayCall runs the work after the Inspector finishes drawing; opening scenes
    // in the middle of OnInspectorGUI causes layout errors.
    private void DrawStep(string label, string firstLabel, Action first, string secondLabel, Action second)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(firstLabel, GUILayout.Height(ButtonHeight)))
            {
                EditorApplication.delayCall += () => { first(); Repaint(); };
            }
            if (GUILayout.Button(secondLabel, GUILayout.Height(ButtonHeight)))
            {
                EditorApplication.delayCall += () => { second(); Repaint(); };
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
