using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ThemedTextMigrator))]
public class ThemedTextMigratorEditor : Editor
{
    private const float ReportHeight = 320f;

    private Vector2 reportScroll;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Adds ThemedText to existing text so the theme's font applies everywhere. Size and color stay as " +
            "they are. Press Preview first: it changes nothing and lists what Apply would do.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();
        DrawButtons((ThemedTextMigrator)target);
        DrawReport(((ThemedTextMigrator)target).LastReport);
    }

    // delayCall runs the work after the Inspector finishes drawing; opening scenes
    // in the middle of OnInspectorGUI causes layout errors.
    private void DrawButtons(ThemedTextMigrator migrator)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Preview", GUILayout.Height(28)))
            {
                EditorApplication.delayCall += () => { migrator.Preview(); Repaint(); };
            }
            if (GUILayout.Button("Apply", GUILayout.Height(28)))
            {
                EditorApplication.delayCall += () => { migrator.Apply(); Repaint(); };
            }
        }
    }

    private void DrawReport(string report)
    {
        if (string.IsNullOrEmpty(report)) return;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Last report", EditorStyles.boldLabel);
        reportScroll = EditorGUILayout.BeginScrollView(reportScroll, GUILayout.Height(ReportHeight));
        float width = EditorGUIUtility.currentViewWidth - 40f;
        float height = EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(report), width);
        EditorGUILayout.SelectableLabel(report, EditorStyles.wordWrappedLabel, GUILayout.Height(height));
        EditorGUILayout.EndScrollView();
    }
}
