using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JournalTrackerSetup))]
public class JournalTrackerSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Commit first. This builds the HUD tracker prefab (and its mobile variant), puts one in each HUD, turns the " +
            "Quest Log into the Journal, fills each quest's Giver from the NPCs, and removes the old QuestUI, QusetTracker " +
            "and EventTracker components. Old children are kept under disabled 'Legacy UI' objects. Running it again " +
            "rebuilds the Journal window and the trackers in place.",
            MessageType.Info);
        DrawDefaultInspector();

        JournalTrackerSetup setup = (JournalTrackerSetup)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-draw causes layout errors.
        if (GUILayout.Button("Build Journal and HUD Tracker", GUILayout.Height(28f)))
        {
            EditorApplication.delayCall += () => { setup.Run(); Repaint(); };
        }
    }
}
