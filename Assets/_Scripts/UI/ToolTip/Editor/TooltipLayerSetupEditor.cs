using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TooltipLayerSetup))]
public class TooltipLayerSetupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Adds 'PlayerUI/Tooltip Layer' to the Player prefab, with a TooltipPresenter and the kit " +
            "tooltip. Commit first. After checking it in Play Mode, delete this tool's Editor folder and this asset.",
            MessageType.Info);

        DrawDefaultInspector();
        EditorGUILayout.Space();

        // delayCall runs it after this Inspector finishes drawing, as the UI Kit Builder does.
        if (GUILayout.Button("Add Tooltip Layer To Player Prefab", GUILayout.Height(28)))
        {
            EditorApplication.delayCall += ((TooltipLayerSetup)target).Run;
        }
    }
}
