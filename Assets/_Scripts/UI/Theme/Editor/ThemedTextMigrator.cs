using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>
/// Editor-only asset that moves existing text onto the UI theme and off old fonts:
/// 1. Add ThemedText to text using the old fonts (size and color are left alone).
/// 2. Bake the Default theme's font into each themed text's saved font.
/// 3. Replace every remaining use of the old fonts with the replacement font, keeping outline looks.
/// 4. Check nothing references the old fonts, then move them to the Recycle Bin.
/// Create one with Create > Scriptable Objects > UI > Themed Text Migrator. Preview before Apply.
/// Every step only changes what still needs changing, so each is safe to run again.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Themed Text Migrator")]
public class ThemedTextMigrator : ScriptableObject
{
    private const string ReplacementFontPath = "Assets/TextMesh Pro/Fonts/Dream Orphans SDF.asset";
    // TextMesh Pro's own fonts (LiberationSans) live here and are always kept.
    private const string KeptFontsFolder = "Assets/TextMesh Pro/Resources/";

    [SerializeField] private UIThemeSettings themeSettings;
    [Tooltip("The font everything moves to in Step 3. Empty = the Default theme's Body font.")]
    [SerializeField] private TMP_FontAsset replacementFont;
    [Tooltip("Fonts to move away from. Use 'Find Old Fonts' to fill this with every font except the " +
             "replacement and TextMesh Pro's own. Step 1 only adds ThemedText to text using these.")]
    [FormerlySerializedAs("onlyTextUsingFonts")]
    [SerializeField] private TMP_FontAsset[] oldFonts;
    [SerializeField] private string[] prefabFolders = { "Assets/Prefabs" };
    [SerializeField] private SceneAsset[] scenes;
    [Tooltip("Pre-pick each text's style role from its current size. Only matters once Apply Size is turned on.")]
    [SerializeField] private bool guessStyleFromFontSize = true;

    [NonSerialized] private string lastReport = string.Empty;

    public string LastReport => lastReport;

    private TMP_FontAsset ReplacementFont
    {
        get
        {
            if (replacementFont != null) return replacementFont;
            UITheme theme = themeSettings != null ? themeSettings.DefaultTheme : null;
            return theme != null ? theme.GetTextStyle(UITextStyleRole.Body).Font : null;
        }
    }

    // Called by Unity when the asset is created.
    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        replacementFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ReplacementFontPath);
        oldFonts = CollectOldFonts();
        scenes = new[]
        {
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Beach.unity"),
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/CharacterSelect.unity")
        };
    }

    public void FindOldFonts()
    {
        if (ReplacementFont == null)
        {
            EditorUtility.DisplayDialog("Find Old Fonts", "Assign the Replacement Font first.", "OK");
            return;
        }
        Undo.RecordObject(this, "Find Old Fonts");
        oldFonts = CollectOldFonts();
        EditorUtility.SetDirty(this);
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

    public void PreviewReplace() => RunIfValid(CreateReplacePass(), false);

    public void ApplyReplace()
    {
        TMP_FontAsset font = ReplacementFont;
        string fontName = font != null ? font.name : "the replacement font";
        if (Confirm("Replace Old Fonts",
                $"This switches every text using an old font to {fontName} in the listed prefabs and scenes, " +
                "creates outline presets for it where needed, and saves everything."))
        {
            RunIfValid(CreateReplacePass(), true);
        }
    }

    public void CheckOldFontReferences()
    {
        OldFontReferenceChecker checker = CreateChecker();
        if (!checker.HasOldFonts)
        {
            EditorUtility.DisplayDialog("Check Old Font References", "The Old Fonts list is empty.", "OK");
            return;
        }
        List<string> references = FindReferencesWithProgress(checker);
        if (references == null) return;

        List<string> deletable = checker.FindDeletableFiles();
        lastReport = checker.Describe(references, deletable);
        string result = references.Count == 0
            ? $"Clean. {deletable.Count} files can be moved to the Recycle Bin."
            : $"Still referenced in {references.Count} places.";
        EditorUtility.DisplayDialog("Check Old Font References", result + "\n\nThe full list is in the Inspector.", "OK");
    }

    public void MoveOldFontsToTrash()
    {
        OldFontReferenceChecker checker = CreateChecker();
        if (!checker.HasOldFonts)
        {
            EditorUtility.DisplayDialog("Move Old Fonts To Trash", "The Old Fonts list is empty.", "OK");
            return;
        }
        List<string> references = FindReferencesWithProgress(checker);
        if (references == null) return;

        List<string> files = checker.FindDeletableFiles();
        if (references.Count > 0)
        {
            lastReport = checker.Describe(references, files);
            EditorUtility.DisplayDialog("Move Old Fonts To Trash",
                $"Not done: the old fonts are still referenced in {references.Count} places. See the Inspector.", "OK");
            return;
        }
        if (!ConfirmTrash(files)) return;

        List<string> failed = new List<string>();
        AssetDatabase.MoveAssetsToTrash(files.ToArray(), failed);
        lastReport = $"Moved {files.Count - failed.Count} files to the Recycle Bin.\n" +
                     (failed.Count > 0 ? "FAILED:\n  - " + string.Join("\n  - ", failed) : "");
    }

    private IThemedTextPass CreateAddPass()
    {
        ThemedTextAdder adder = new ThemedTextAdder(themeSettings, new SerializedFieldWriter(), oldFonts,
            guessStyleFromFontSize);
        return new ThemedTextAddPass(adder, IsScannedPrefab);
    }

    private IThemedTextPass CreateBakePass()
    {
        UITheme theme = themeSettings != null ? themeSettings.DefaultTheme : null;
        return theme != null ? new ThemedTextBakePass(theme, oldFonts) : null;
    }

    private IThemedTextPass CreateReplacePass()
    {
        TMP_FontAsset font = ReplacementFont;
        return font != null ? new ThemedFontReplacePass(font, oldFonts, new FontPresetFactory(font)) : null;
    }

    private OldFontReferenceChecker CreateChecker() => new OldFontReferenceChecker(oldFonts, AssetDatabase.GetAssetPath(this));

    private List<string> FindReferencesWithProgress(OldFontReferenceChecker checker)
    {
        try
        {
            return checker.FindReferences();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private TMP_FontAsset[] CollectOldFonts()
    {
        TMP_FontAsset keep = ReplacementFont;
        List<TMP_FontAsset> found = new List<TMP_FontAsset>();
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith(KeptFontsFolder, StringComparison.Ordinal)) continue;
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null && font != keep) found.Add(font);
        }
        return found.ToArray();
    }

    private bool Confirm(string title, string message)
    {
        return EditorUtility.DisplayDialog(title,
            message + "\n\nIt can't be undone with Ctrl+Z. Commit to git first so you can roll back.",
            "Apply", "Cancel");
    }

    private bool ConfirmTrash(List<string> files)
    {
        return EditorUtility.DisplayDialog("Move Old Fonts To Trash",
            $"Nothing references the old fonts. Move these {files.Count} files to the Recycle Bin?\n\n" +
            string.Join("\n", files),
            "Move to Recycle Bin", "Cancel");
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
            pass.Begin(report, apply);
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
        else if (pass == null) problem = "Assign a Replacement Font, and make sure the Theme Settings asset has a Default Theme.";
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
