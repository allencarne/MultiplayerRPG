using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ConnectionMenuUIBuilder))]
public class ConnectionMenuUIBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Open the Beach scene, then press Rebuild. The menu's visuals are rebuilt from the UI kit and the " +
            "Default theme and re-wired to ConnectionMenu. Its services are kept. The old visuals are kept, disabled, " +
            "under 'Legacy UI'. The rebuild is one Undo step and nothing is saved until you save the scene.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        ConnectionMenuUIBuilder builder = (ConnectionMenuUIBuilder)target;

        // delayCall runs after this Inspector finishes drawing; dialogs and big scene edits
        // in the middle of OnInspectorGUI cause layout errors.
        if (GUILayout.Button("Rebuild Connection Menu UI", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += builder.Rebuild;
        }

        if (GUILayout.Button("Delete Legacy UI"))
        {
            EditorApplication.delayCall += builder.DeleteLegacyUI;
        }
    }
}
