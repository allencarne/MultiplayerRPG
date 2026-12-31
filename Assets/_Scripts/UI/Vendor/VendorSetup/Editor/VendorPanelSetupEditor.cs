using UnityEditor;
using UnityEngine;

/// <summary>The Vendor Panel Setup's Inspector: what it does and the button that runs it.</summary>
[CustomEditor(typeof(VendorPanelSetup))]
public class VendorPanelSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. This rebuilds the Vendor Panel in the player prefab with the UI kit, wires VendorInfoPanel, " +
            "and keeps the old children under a disabled 'Legacy UI' object. Runs once.",
            MessageType.Info);
        DrawDefaultInspector();

        VendorPanelSetup setup = (VendorPanelSetup)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Build Vendor Panel", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { setup.Run(); Repaint(); };
        }
    }
}
