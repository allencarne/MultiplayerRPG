using UnityEditor;
using UnityEngine;

/// <summary>The Upgrade Panel Setup's Inspector: what it does and the button that runs it.</summary>
[CustomEditor(typeof(UpgradePanelSetup))]
public class UpgradePanelSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. This rebuilds the Upgrade Panel in the player prefab with the UI kit, wires UpgradeUI, " +
            "re-points the inventory's right-click Upgrade, and keeps the old children under a disabled 'Legacy UI' object. Runs once.",
            MessageType.Info);
        DrawDefaultInspector();

        UpgradePanelSetup setup = (UpgradePanelSetup)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Build Upgrade Panel", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { setup.Run(); Repaint(); };
        }
        if (GUILayout.Button("Add Item Controls", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { setup.AddExtras(); Repaint(); };
        }
    }
}
