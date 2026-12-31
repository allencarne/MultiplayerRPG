using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ONE-TIME TOOL. Creates the chat's data assets and Prefab_UI_ChatWindow, then puts the chat in
/// Prefab_Player's desktop HUD in place of the old placeholder Chat Box.
/// Commit first. After checking the result in Play Mode, delete this folder and the tool asset.
/// </summary>
[CreateAssetMenu(fileName = "ChatWindowTool", menuName = "Scriptable Objects/UI/Migration/Chat Window Tool")]
public class ChatWindowTool : ScriptableObject
{
    private const string DialogTitle = "Chat Window Tool";

    public void Run()
    {
        if (!CanRun(out UIThemeSettings settings, out string problem))
        {
            EditorUtility.DisplayDialog(DialogTitle, problem, "OK");
            return;
        }

        List<string> report = new List<string>();
        SerializedFieldWriter writer = new SerializedFieldWriter();
        new ChatAssetFactory(writer, report).Build(out ChatCategoryLibrary library, out ChatTabPreset preset);
        AssetDatabase.SaveAssets();

        GameObject chatWindow = BuildPrefab(settings, writer, report);
        if (chatWindow != null) new ChatHudPlacer(writer, report).Place(chatWindow, library, preset);
        else report.Add("Prefab_Player was not changed, because the chat window prefab is missing.");

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(DialogTitle, string.Join("\n", report), "OK");
    }

    // Built in a temporary additive scene so the scene you have open is never touched.
    private GameObject BuildPrefab(UIThemeSettings settings, SerializedFieldWriter writer, List<string> report)
    {
        Scene previousActive = SceneManager.GetActiveScene();
        Scene workScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(workScene);
        try
        {
            UIKitElements kit = new UIKitElements(settings, settings.DefaultTheme, writer);
            return new ChatWindowPrefabFactory(kit, settings, writer, report).LoadOrBuild();
        }
        finally
        {
            SceneManager.SetActiveScene(previousActive);
            EditorSceneManager.CloseScene(workScene, true);
        }
    }

    private bool CanRun(out UIThemeSettings settings, out string problem)
    {
        problem = null;
        settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (settings == null || settings.DefaultTheme == null) problem = "Build the UI kit first: the theme settings asset is missing.";
        else
        {
            UIKitElements kit = new UIKitElements(settings, settings.DefaultTheme, new SerializedFieldWriter());
            string missing = kit.FindMissingKitPrefab(UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.TabName, UIKitPrefabFactory.PanelInsetName,
                UIKitPrefabFactory.ListRowName, UIKitPrefabFactory.WindowName, UIKitPrefabFactory.ToggleName,
                UIKitPrefabFactory.InputFieldName, UIKitPrefabFactory.TextSmallName);
            if (missing != null) problem = $"The kit prefab '{missing}' is missing. Run the UI Kit Builder first.";
            else if (AssetDatabase.LoadAssetAtPath<GameObject>(ChatHudPlacer.PlayerPrefabPath) == null) problem = "Prefab_Player wasn't found at " + ChatHudPlacer.PlayerPrefabPath;
        }
        return problem == null;
    }
}
