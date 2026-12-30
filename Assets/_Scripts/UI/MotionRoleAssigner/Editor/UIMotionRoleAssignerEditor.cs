using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UIMotionRoleAssigner))]
public class UIMotionRoleAssignerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. Preview lists every UIAppear and UIStaggerChildren still set to Custom in the prefabs, the " +
            "role each would get and how its timing would change. Apply sets those roles, so the panels take their " +
            "motion from the shared UI Motion Profile. Anything that fits no role is left as it is. Delays are kept.",
            MessageType.Info);
        DrawDefaultInspector();

        UIMotionRoleAssigner assigner = (UIMotionRoleAssigner)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Preview", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { assigner.Preview(); Repaint(); };
        }
        if (GUILayout.Button("Apply", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { assigner.Apply(); Repaint(); };
        }
        EditorGUILayout.EndHorizontal();
    }
}
