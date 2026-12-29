using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UIKitBuilder))]
public class UIKitBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Build UI Kit creates the Default and Test themes, the theme settings asset, the kit prefabs " +
            "in Assets/Prefabs/UI/Kit and the Assets/Scenes/UIKit_Sandbox scene. Existing files are kept, never overwritten.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        UIKitBuilder builder = (UIKitBuilder)target;

        // delayCall runs the build after this Inspector finishes drawing; opening and closing
        // scenes in the middle of OnInspectorGUI causes layout errors.
        if (GUILayout.Button("Build UI Kit", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += builder.BuildKit;
        }

        if (GUILayout.Button("Add Theme Loader To Active Scene"))
        {
            EditorApplication.delayCall += builder.AddThemeLoaderToActiveScene;
        }
    }
}
