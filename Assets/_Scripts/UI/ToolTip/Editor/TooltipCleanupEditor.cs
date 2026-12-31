using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TooltipCleanup))]
public class TooltipCleanupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Deletes the old tooltip objects from the Attribute Panel, World Map and Player prefabs. " +
            "Commit first. After checking it in Play Mode, delete this Editor folder, its assets, and the old " +
            "ToolTip, StatTooltip, MapTooltip and EquipmentItem scripts.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs it after this Inspector finishes drawing, as the UI Kit Builder does.
        if (GUILayout.Button("Delete The Old Tooltip Objects", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((TooltipCleanup)target).Run;
        }
    }
}
