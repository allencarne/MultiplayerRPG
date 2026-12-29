using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only asset that moves existing text onto the UI theme, in two steps:
/// 1. Add ThemedText to text using the old fonts (size and color are left alone).
/// 2. Bake the Default theme's font into each text's saved font, so the Editor matches the game
///    and the old fonts can be deleted.
/// Create one with Create > Scriptable Objects > UI > Themed Text Migrator. Preview before Apply.
/// Both steps only change what still needs changing, so they are safe to run again.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Themed Text Migrator")]
public class ThemedTextMigrator : ScriptableObject
{
    private const string DefaultFontPath = "Assets/TextMesh Pro/Fonts/Font_Retro Gaming SDF.asset";

    [SerializeField] private UIThemeSettings themeSettings;
    [Tooltip("The old fonts. Step 1 only adds ThemedText to text using one of these (empty = every font). " +
             "Step 2 lists any text still using one of these.")]
    [SerializeField] private TMP_FontAsset[] onlyTextUsingFonts;
    [SerializeField] private string[] prefabFolders = { "Assets/Prefabs" };
    [SerializeField] private SceneAsset[] scenes;
    [Tooltip("Pre-pick each text's style role from its current size. Only matters once Apply Size is turned on.")]
    [SerializeField] private bool guessStyleFromFontSize = true;

    [NonSerialized] private string lastReport = string.Empty;

    public string LastReport => lastReport;

    // Called by Unity when the asset is created.
    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        TMP_FontAsset defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);
        onlyTextUsingFonts = defaultFont != null ? new[] { defaultFont } : new TMP_FontAsset[0];
        scenes = new[]
        {
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Beach.unity"),
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/CharacterSelect.unity")
        };
    }

    public void PreviewAdd() => RunIfValid(CreateAddPass(), false);

    public void ApplyAdd()
    {
        if (Confirm("Add ThemedText", "This adds ThemedText to text in the listed prefabs and scenes, and saves them."))
        {
            RunIfValid(CreateAddPass(), true);
        }
    }

    public void PreviewBake() => RunIfValid(CreateBakePass(), false);

    public void ApplyBake()
    {
        if (Confirm("Bake Theme Fonts",
                "This writes the Default theme's fonts into the saved font of every themed text in the listed " +
                "prefabs and scenes, and saves them."))
        {
            RunIfValid(CreateBakePass(), true);
        }
    }

    private IThemedTextPass CreateAddPass()
    {
        ThemedTextAdder adder = new ThemedTextAdder(themeSettings, new SerializedFieldWriter(), onlyTextUsingFonts,
            guessStyleFromFontSize);
        return new ThemedTextAddPass(adder, IsScannedPrefab);
    }

    private IThemedTextPass CreateBakePass()
    {
        UITheme theme = themeSettings != null ? themeSettings.DefaultTheme : null;
        return theme != null ? new ThemedTextBakePass(theme, onlyTextUsingFonts) : null;
    }

    private bool Confirm(string title, string message)
    {
        return EditorUtility.DisplayDialog(title,
            message + "\n\nIt can't be undone with Ctrl+Z. Commit to git first so you can roll back.",
            "Apply", "Cancel");
    }

    private void RunIfValid(IThemedTextPass pass, bool apply)
    {
        if (!CanRun(pass, out string problem))
        {
            EditorUtility.DisplayDialog("Themed Text Migrator", problem, "OK");
            return;
        }
        if (apply && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ThemedTextMigrationReport report = new ThemedTextMigrationReport(pass.PreviewVerb, pass.ApplyVerb, apply);
        try
        {
            if (ProcessPrefabs(pass, report, apply)) ProcessScenes(pass, report, apply);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (apply) AssetDatabase.SaveAssets();
        }

        lastReport = report.ToText();
        EditorUtility.DisplayDialog(pass.Name, report.Summary(), "OK");
    }

    /// <returns>False if the user cancelled.</returns>
    private bool ProcessPrefabs(IThemedTextPass pass, ThemedTextMigrationReport report, bool apply)
    {
        List<string> paths = FindPrefabPaths();
        for (int i = 0; i < paths.Count; i++)
        {
            if (EditorUtility.DisplayCancelableProgressBar(pass.Name, paths[i], (float)i / paths.Count))
            {
                report.MarkCancelled();
                return false;
            }
            ProcessPrefab(paths[i], pass, report, apply);
        }
        return true;
    }

    private void ProcessPrefab(string path, IThemedTextPass pass, ThemedTextMigrationReport report, bool apply)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int count = pass.Process(root, path, report, apply);
            if (count == 0) return;
            if (!apply)
            {
                report.NoteChangedFile(path, count);
                return;
            }

            // Unity won't save a prefab that has missing scripts; report it instead of failing silently.
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (saved) report.NoteChangedFile(path, count);
            else report.NoteFailedSave(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void ProcessScenes(IThemedTextPass pass, ThemedTextMigrationReport report, bool apply)
    {
        foreach (SceneAsset sceneAsset in scenes)
        {
            if (sceneAsset == null) continue;
            string path = AssetDatabase.GetAssetPath(sceneAsset);
            EditorUtility.DisplayProgressBar(pass.Name, path, 1f);
            ProcessScene(path, pass, report, apply);
        }
    }

    private void ProcessScene(string path, IThemedTextPass pass, ThemedTextMigrationReport report, bool apply)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                count += pass.Process(root, path, report, apply);
            }
            if (count == 0) return;
            report.NoteChangedFile(path, count);
            if (!apply) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private List<string> FindPrefabPaths()
    {
        List<string> paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", prefabFolders))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (IsScannedPrefab(path)) paths.Add(path);
        }
        return paths;
    }

    private bool IsScannedPrefab(string path)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return false;
        foreach (string folder in prefabFolders)
        {
            if (!string.IsNullOrEmpty(folder) && path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private bool CanRun(IThemedTextPass pass, out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (themeSettings == null) problem = "Assign the Theme Settings asset (SO_UIThemeSettings).";
        else if (pass == null) problem = "The Theme Settings asset has no Default Theme assigned.";
        else if (!AllFoldersExist(out string missing)) problem = $"Prefab folder '{missing}' doesn't exist.";
        else if (HasUntitledScene()) problem = "Save your open scene first. Unity can't open other scenes next to an untitled one.";
        return problem == null;
    }

    private bool AllFoldersExist(out string missing)
    {
        missing = null;
        foreach (string folder in prefabFolders)
        {
            if (AssetDatabase.IsValidFolder(folder)) continue;
            missing = folder;
            return false;
        }
        return true;
    }

    private bool HasUntitledScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) return true;
        }
        return false;
    }
}
