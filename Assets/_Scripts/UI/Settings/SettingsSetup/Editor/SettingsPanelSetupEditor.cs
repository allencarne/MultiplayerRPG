using UnityEditor;
using UnityEngine;

/// <summary>The Settings Panel Setup's Inspector: what it does and the button that runs it.</summary>
[CustomEditor(typeof(SettingsPanelSetup))]
public class SettingsPanelSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first, and press Build UI Kit first (it adds the slider, toggle and stepper). This creates the " +
            "starting settings in ScriptableObjects/UI/Settings, rebuilds the Settings Panel in the player prefab, and " +
            "keeps the old children under a disabled 'Legacy UI' object. Runs once.",
            MessageType.Info);
        DrawDefaultInspector();

        SettingsPanelSetup setup = (SettingsPanelSetup)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Build Settings Panel", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { setup.Run(); Repaint(); };
        }
    }
}
