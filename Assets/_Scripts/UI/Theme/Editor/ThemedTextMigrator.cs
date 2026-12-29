using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only asset that adds ThemedText to existing text objects in prefabs and scenes, so the
/// theme's font applies everywhere. Size and color are left as they are (Apply Size/Color off).
/// Create one with Create > Scriptable Objects > UI > Themed Text Migrator, press Preview, then Apply.
/// </summary>
/// <remarks>
/// Each text is handled in the prefab that owns it: text inside a nested prefab or a variant's
/// base is skipped here and picked up when that prefab is processed, so instances inherit it
/// instead of getting overrides. Running it again only adds what is still missing.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Themed Text Migrator")]
public class ThemedTextMigrator : ScriptableObject
{
    private const string DialogTitle = "Themed Text Migrator";
    private const string DefaultFontPath = "Assets/TextMesh Pro/Fonts/Font_Retro Gaming SDF.asset";

    [SerializeField] private UIThemeSettings themeSettings;
    [Tooltip("Only text currently using one of these fonts gets ThemedText. Leave empty for every font.")]
    [SerializeField] private TMP_FontAsset[] onlyTextUsingFonts;
    [SerializeField] private string[] prefabFolders = { "Assets/Prefabs" };
    [SerializeField] private string[] excludedFolders = { "Assets/Prefabs/UI/Kit" };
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

    public void Preview() => Run(false);

    public void Apply()
    {
        bool confirmed = EditorUtility.DisplayDialog(DialogTitle,
            "This adds ThemedText to text in the listed prefabs and scenes, and saves them.\n\n" +
            "It can't be undone with Ctrl+Z. Commit to git first so you can roll back.",
            "Apply", "Cancel");
        if (confirmed) Run(true);
    }

    private void Run(bool apply)
    {
        if (!CanRun(out string problem))
        {
            EditorUtility.DisplayDialog(DialogTitle, problem, "OK");
            return;
        }
        if (apply && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ThemedTextMigrationReport report = new ThemedTextMigrationReport(apply);
        ThemedTextAdder adder = new ThemedTextAdder(themeSettings, new SerializedFieldWriter(), onlyTextUsingFonts,
            guessStyleFromFontSize);
        try
        {
            if (ProcessPrefabs(adder, report, apply)) ProcessScenes(adder, report, apply);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (apply) AssetDatabase.SaveAssets();
        }

        lastReport = report.ToText();
        EditorUtility.DisplayDialog(DialogTitle, report.Summary(), "OK");
    }

    /// <returns>False if the user cancelled.</returns>
    private bool ProcessPrefabs(ThemedTextAdder adder, ThemedTextMigrationReport report, bool apply)
    {
        List<string> paths = FindPrefabPaths();
        for (int i = 0; i < paths.Count; i++)
        {
            if (EditorUtility.DisplayCancelableProgressBar(DialogTitle, paths[i], (float)i / paths.Count))
            {
                report.MarkCancelled();
                return false;
            }
            ProcessPrefab(paths[i], adder, report, apply);
        }
        return true;
    }

    private void ProcessPrefab(string path, ThemedTextAdder adder, ThemedTextMigrationReport report, bool apply)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int count = ProcessHierarchy(root, path, adder, report, apply);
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

    private void ProcessScenes(ThemedTextAdder adder, ThemedTextMigrationReport report, bool apply)
    {
        foreach (SceneAsset sceneAsset in scenes)
        {
            if (sceneAsset == null) continue;
            string path = AssetDatabase.GetAssetPath(sceneAsset);
            EditorUtility.DisplayProgressBar(DialogTitle, path, 1f);
            ProcessScene(path, adder, report, apply);
        }
    }

    private void ProcessScene(string path, ThemedTextAdder adder, ThemedTextMigrationReport report, bool apply)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                count += ProcessHierarchy(root, path, adder, report, apply);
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

    private int ProcessHierarchy(GameObject root, string path, ThemedTextAdder adder, ThemedTextMigrationReport report,
        bool apply)
    {
        int count = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (adder.HasThemedText(text)) continue;
            bool usesTargetFont = adder.UsesTargetFont(text);
            if (PrefabUtility.IsPartOfPrefabInstance(text))
            {
                if (usesTargetFont) NoteIfSourceNotScanned(text, report);
                continue;
            }
            if (!usesTargetFont)
            {
                report.CountOtherFont();
                continue;
            }

            bool applyFont = !adder.UsesMaterialPreset(text);
            if (!applyFont) report.NoteMaterialPreset(path, text.name, text.fontSharedMaterial.name);
            if (apply) adder.Add(text, applyFont);
            count++;
        }
        return count;
    }

    // Text from a nested prefab is handled in that prefab, unless that prefab isn't being scanned.
    private void NoteIfSourceNotScanned(TMP_Text text, ThemedTextMigrationReport report)
    {
        string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(text);
        if (!IsScannedPrefab(sourcePath)) report.NoteUncoveredPrefab(sourcePath);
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
        return IsUnderAny(path, prefabFolders) && !IsUnderAny(path, excludedFolders);
    }

    private bool IsUnderAny(string path, string[] folders)
    {
        if (folders == null) return false;
        foreach (string folder in folders)
        {
            if (!string.IsNullOrEmpty(folder) && path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private bool CanRun(out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (themeSettings == null) problem = "Assign the Theme Settings asset (SO_UIThemeSettings).";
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
