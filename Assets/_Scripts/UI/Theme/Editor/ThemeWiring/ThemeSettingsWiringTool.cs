using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ONE-TIME tool: assigns the UI theme settings asset to every empty "themeSettings" field in prefabs,
/// scenes and ScriptableObjects, after colours moved into the UI theme.
/// Create one with Create > Scriptable Objects > UI > Theme Settings Wiring Tool, Preview, then Apply.
/// Delete this folder (and the asset) once it has run and the game looks right.
/// </summary>
/// <remarks>
/// Components inside a nested prefab instance are skipped: they get the value from their own prefab,
/// which this tool fixes directly. That way no per-instance overrides are created.
/// Only empty fields are touched, so it is safe to run again.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Theme Settings Wiring Tool")]
public class ThemeSettingsWiringTool : ScriptableObject
{
    private const string FieldName = "themeSettings";
    private const string FieldType = "PPtr<$UIThemeSettings>";

    [Tooltip("The asset every empty themeSettings field is set to.")]
    [SerializeField] private UIThemeSettings settingsAsset;
    [SerializeField] private string[] prefabFolders = { "Assets/Prefabs" };
    [SerializeField] private string[] assetFolders = { "Assets/ScriptableObjects" };
    [Tooltip("Empty = every scene in Build Settings.")]
    [SerializeField] private SceneAsset[] scenes;

    [NonSerialized] private string lastReport = string.Empty;
    [NonSerialized] private readonly StringBuilder report = new StringBuilder();
    [NonSerialized] private int fieldCount;
    [NonSerialized] private int fileCount;

    public string LastReport => lastReport;

    // Called by Unity when the asset is created.
    private void Reset()
    {
        settingsAsset = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
    }

    public void Preview() => Run(false);

    public void Apply()
    {
        bool isConfirmed = EditorUtility.DisplayDialog("Wire Theme Settings",
            "This sets every empty themeSettings field in the listed prefabs, scenes and assets, and saves them.\n\n" +
            "It can't be undone with Ctrl+Z. Commit to git first so you can roll back.", "Apply", "Cancel");
        if (isConfirmed) Run(true);
    }

    private void Run(bool apply)
    {
        if (!CanRun(out string problem))
        {
            EditorUtility.DisplayDialog("Wire Theme Settings", problem, "OK");
            return;
        }
        if (apply && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        report.Clear();
        fieldCount = 0;
        fileCount = 0;
        try
        {
            if (ProcessPrefabs(apply))
            {
                ProcessScenes(apply);
                ProcessAssets(apply);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (apply) AssetDatabase.SaveAssets();
        }

        string verb = apply ? "Set" : "Would set";
        lastReport = $"{verb} {fieldCount} fields in {fileCount} files.\n\n{report}";
        EditorUtility.DisplayDialog("Wire Theme Settings", $"{verb} {fieldCount} fields in {fileCount} files.\n\nThe full list is in the Inspector.", "OK");
    }

    /// <returns>False if the user cancelled.</returns>
    private bool ProcessPrefabs(bool apply)
    {
        List<string> paths = FindPaths("t:Prefab", prefabFolders);
        for (int i = 0; i < paths.Count; i++)
        {
            if (EditorUtility.DisplayCancelableProgressBar("Wire Theme Settings", paths[i], (float)i / paths.Count))
            {
                report.AppendLine("CANCELLED part-way through the prefabs.");
                return false;
            }
            ProcessPrefab(paths[i], apply);
        }
        return true;
    }

    private void ProcessPrefab(string path, bool apply)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            List<string> changed = WireHierarchy(root, apply);
            if (changed.Count == 0) return;
            if (apply)
            {
                // Unity won't save a prefab that has missing scripts; report it instead of failing silently.
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                {
                    report.AppendLine($"FAILED TO SAVE {path} (missing scripts?)");
                    return;
                }
            }
            NoteFile(path, changed);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void ProcessScenes(bool apply)
    {
        foreach (string path in FindScenePaths())
        {
            EditorUtility.DisplayProgressBar("Wire Theme Settings", path, 1f);
            ProcessScene(path, apply);
        }
    }

    private void ProcessScene(string path, bool apply)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            List<string> changed = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects()) changed.AddRange(WireHierarchy(root, apply));
            if (changed.Count == 0) return;
            NoteFile(path, changed);
            if (!apply) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private void ProcessAssets(bool apply)
    {
        foreach (string path in FindPaths("t:ScriptableObject", assetFolders))
        {
            List<string> changed = new List<string>();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is ScriptableObject && TryWire(asset, apply)) changed.Add(asset.GetType().Name);
            }
            if (changed.Count > 0) NoteFile(path, changed);
        }
    }

    private List<string> WireHierarchy(GameObject root, bool apply)
    {
        List<string> changed = new List<string>();
        foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            // Null = missing script. Nested prefab parts are fixed in their own prefab.
            if (behaviour == null || PrefabUtility.IsPartOfPrefabInstance(behaviour)) continue;
            if (TryWire(behaviour, apply)) changed.Add($"{behaviour.GetType().Name} on {behaviour.name}");
        }
        return changed;
    }

    private bool TryWire(UnityEngine.Object target, bool apply)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(FieldName);
        if (property == null || property.propertyType != SerializedPropertyType.ObjectReference) return false;
        if (property.type != FieldType || property.objectReferenceValue != null) return false;
        if (!apply) return true;

        property.objectReferenceValue = settingsAsset;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (!(target is Component)) EditorUtility.SetDirty(target);
        return true;
    }

    private void NoteFile(string path, List<string> changed)
    {
        fileCount++;
        fieldCount += changed.Count;
        report.AppendLine($"{path} ({changed.Count})");
        foreach (string item in changed) report.AppendLine($"  - {item}");
    }

    private List<string> FindPaths(string filter, string[] folders)
    {
        List<string> paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets(filter, folders))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!paths.Contains(path)) paths.Add(path);
        }
        return paths;
    }

    private List<string> FindScenePaths()
    {
        List<string> paths = new List<string>();
        if (scenes != null && scenes.Length > 0)
        {
            foreach (SceneAsset scene in scenes)
            {
                if (scene != null) paths.Add(AssetDatabase.GetAssetPath(scene));
            }
            return paths;
        }
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (!string.IsNullOrEmpty(scene.path)) paths.Add(scene.path);
        }
        return paths;
    }

    private bool CanRun(out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (settingsAsset == null) problem = "Assign the Settings Asset (SO_UIThemeSettings).";
        else if (!FoldersExist(prefabFolders, out string missing) || !FoldersExist(assetFolders, out missing))
            problem = $"Folder '{missing}' doesn't exist.";
        else if (HasUntitledScene()) problem = "Save your open scene first. Unity can't open other scenes next to an untitled one.";
        return problem == null;
    }

    private bool FoldersExist(string[] folders, out string missing)
    {
        missing = null;
        foreach (string folder in folders)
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
