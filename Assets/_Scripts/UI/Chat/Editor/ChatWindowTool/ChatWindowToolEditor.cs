using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChatWindowTool))]
public class ChatWindowToolEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "One-time tool. Creates the chat assets and Prefab_UI_ChatWindow, adds a ChatFeed to Prefab_Player's PlayerUI, " +
            "and puts the chat window in the desktop HUD. The old 'Chat Box' moves into a disabled 'Legacy UI (old, disabled)' child.\n\n" +
            "Commit first. After checking it in Play Mode, delete the Legacy child, this asset and the ChatWindowTool folder.",
            MessageType.Info);

        if (GUILayout.Button("Build Chat Window", GUILayout.Height(28f)))
        {
            ChatWindowTool tool = (ChatWindowTool)target;
            // Runs after the Inspector has drawn, so the dialogs and asset changes don't break its layout.
            EditorApplication.delayCall += tool.Run;
        }
    }
}
