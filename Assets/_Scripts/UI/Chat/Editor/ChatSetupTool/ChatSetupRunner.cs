using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ONE-TIME TOOL PART. Runs one step of the chat setup and returns what it did, line by line.
/// Prefabs are opened with LoadPrefabContents, changed, saved and closed, so no scene is touched.
/// </summary>
public class ChatSetupRunner
{
    private readonly List<string> report = new List<string>();
    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();
    private UIThemeSettings settings;
    private ChatToolParts parts;
    private ChatHudWiring wiring;

    public IReadOnlyList<string> Report => report;

    public void RunMobile()
    {
        if (!Prepare()) return;
        GameObject mobile = BuildInTempScene(() => new ChatMobilePrefabFactory(parts, settings, report).LoadOrBuild());
        if (mobile == null) return;
        EditPrefab(ChatToolParts.PlayerPrefabPath, root =>
        {
            wiring.PlaceMobileChat(root, mobile);
            wiring.AddMinimapSizes(root);
        });
    }

    public void RunSettings(ChatSetupTool tool)
    {
        if (!Prepare()) return;
        ChatSettingsAssetFactory assets = new ChatSettingsAssetFactory(writer, report);
        if (!assets.Build()) return;
        ChatWordList words = LoadOrCreateWordList(tool.SeedWords);
        EditPrefab(wiring.SettingsPanel, root => wiring.AddChatTab(root, assets.Category));
        EditPrefab(ChatToolParts.DesktopChatPath, wiring.PrepareDesktopChat);
        EditPrefab(ChatToolParts.PlayerPrefabPath, root => wiring.AddSettingsBinder(root, assets, words));
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ChatToolParts.MobileChatPath) == null)
            report.Add("NOTE: the mobile chat isn't built yet, so only the desktop chat follows the settings. Run step 5, then this again.");
    }

    public void RunSystemMessages()
    {
        if (!Prepare()) return;
        EditPrefab(ChatToolParts.PlayerPrefabPath, wiring.AddSystemMessages);
    }

    private bool Prepare()
    {
        settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (settings == null || settings.DefaultTheme == null)
        {
            report.Add("FAILED: the UI theme settings weren't found. Build the UI kit first.");
            return false;
        }
        UIKitElements kit = new UIKitElements(settings, settings.DefaultTheme, writer);
        string missing = kit.FindMissingKitPrefab(UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.TabName, UIKitPrefabFactory.PanelInsetName,
            UIKitPrefabFactory.ListRowName, UIKitPrefabFactory.WindowName, UIKitPrefabFactory.ToggleName, UIKitPrefabFactory.InputFieldName,
            UIKitPrefabFactory.TextSmallName);
        if (!string.IsNullOrEmpty(missing))
        {
            report.Add($"FAILED: the kit prefab {missing} is missing. Rebuild the UI kit first.");
            return false;
        }
        parts = new ChatToolParts(kit, writer);
        wiring = new ChatHudWiring(parts, report);
        return true;
    }

    // Kit prefabs are placed into the active scene, so building happens in a throwaway scene.
    private GameObject BuildInTempScene(System.Func<GameObject> build)
    {
        Scene previous = SceneManager.GetActiveScene();
        Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(temp);
        try
        {
            return build();
        }
        finally
        {
            if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(temp, true);
        }
    }

    private void EditPrefab(string path, System.Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            report.Add("FAILED: " + path + " wasn't found.");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) report.Add("FAILED to save " + path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private ChatWordList LoadOrCreateWordList(string[] seedWords)
    {
        ChatWordList existing = AssetDatabase.LoadAssetAtPath<ChatWordList>(ChatToolParts.WordListPath);
        if (existing != null)
        {
            report.Add("Kept existing " + ChatToolParts.WordListPath);
            return existing;
        }
        ChatWordList words = ScriptableObject.CreateInstance<ChatWordList>();
        AssetDatabase.CreateAsset(words, ChatToolParts.WordListPath);
        SerializedObject fields = new SerializedObject(words);
        SerializedProperty list = fields.FindProperty("words");
        list.arraySize = seedWords.Length;
        for (int i = 0; i < seedWords.Length; i++) list.GetArrayElementAtIndex(i).stringValue = seedWords[i];
        fields.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        report.Add($"Created {ChatToolParts.WordListPath} with {seedWords.Length} words. Add more there.");
        return words;
    }
}
