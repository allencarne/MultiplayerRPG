using UnityEditor;
using UnityEngine;

/// <summary>The World Map Controls Setup's Inspector: what it does and the button that runs it.</summary>
[CustomEditor(typeof(WorldMapControlsSetup))]
public class WorldMapControlsSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. This gives the World Map prefab the minimap's icon buttons (centre, zoom out, zoom in) in a small " +
            "bar, removes the 'Drag to move / Scroll to zoom' hint, and makes the close button an \"X\". Runs once.",
            MessageType.Info);
        DrawDefaultInspector();

        WorldMapControlsSetup setup = (WorldMapControlsSetup)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Update World Map Controls", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { setup.Run(); Repaint(); };
        }
    }
}
