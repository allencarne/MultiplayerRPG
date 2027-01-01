using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SkillBarTool))]
public class SkillBarToolEditor : Editor
{
    private const float ButtonHeight = 28f;

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Commit first, then Build. It adds the cooldown sweep, tints, flash and key labels to both " +
            "skill bars on Prefab_Player and wires SkillBarUI. Running it again skips slots that are already built.\n" +
            "After checking in Play Mode, delete this asset, the SkillBarTool folder and each bar's Legacy child.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        SkillBarTool tool = (SkillBarTool)target;
        // delayCall runs the work after the Inspector finishes drawing; editing prefabs mid-GUI causes layout errors.
        if (GUILayout.Button("Build Skill Bars", GUILayout.Height(ButtonHeight)))
            EditorApplication.delayCall += () => { tool.Build(); Repaint(); };
    }
}
