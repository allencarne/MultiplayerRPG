using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AttributePanelPolish))]
public class AttributePanelPolishEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Commit to git first: it saves the stat row prefab and the player prefab, and " +
            "Edit > Undo can't reverse that. Delete the Attributes/Editor folder afterwards.",
            MessageType.Warning);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs after this Inspector finishes drawing; dialogs and asset edits
        // in the middle of OnInspectorGUI cause layout errors.
        if (GUILayout.Button("Apply Attribute Panel Polish", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((AttributePanelPolish)target).Apply;
        }
    }
}
