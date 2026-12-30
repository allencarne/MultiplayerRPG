using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CharacterSelectUIBuilder))]
public class CharacterSelectUIBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Open the CharacterSelect scene, then press Rebuild. The new UI is built from the UI kit and the " +
            "Default theme, and every script reference and button is re-wired. The old UI is kept, disabled, " +
            "under 'Legacy UI'. The rebuild is one Undo step and nothing is saved until you save the scene.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        CharacterSelectUIBuilder builder = (CharacterSelectUIBuilder)target;

        // delayCall runs after this Inspector finishes drawing; dialogs and big scene edits
        // in the middle of OnInspectorGUI cause layout errors.
        if (GUILayout.Button("Rebuild Character Select UI", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += builder.Rebuild;
        }

        if (GUILayout.Button("Delete Legacy UI"))
        {
            EditorApplication.delayCall += builder.DeleteLegacyUI;
        }
    }
}
