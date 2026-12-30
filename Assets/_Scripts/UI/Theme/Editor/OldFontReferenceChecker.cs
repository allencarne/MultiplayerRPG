using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;

/// <summary>
/// Step 4: finds anything that still references the old font assets, and lists the files that can
/// be removed (each old font asset plus its source .ttf/.otf, unless a kept font was made from it).
/// </summary>
public class OldFontReferenceChecker
{
    private readonly string[] checkedExtensions =
        { ".prefab", ".unity", ".asset", ".mat", ".controller", ".overrideController", ".anim", ".playable" };

    private readonly HashSet<string> oldFontPaths = new HashSet<string>();
    private readonly string ignoredPath;

    public OldFontReferenceChecker(TMP_FontAsset[] oldFonts, string ignoredPath)
    {
        this.ignoredPath = ignoredPath;
        foreach (TMP_FontAsset font in oldFonts)
        {
            if (font != null) oldFontPaths.Add(AssetDatabase.GetAssetPath(font));
        }
    }

    public bool HasOldFonts => oldFontPaths.Count > 0;

    /// <returns>"asset → old font" lines, or null if the user cancelled.</returns>
    public List<string> FindReferences()
    {
        List<string> references = new List<string>();
        string[] paths = AssetDatabase.GetAllAssetPaths();
        for (int i = 0; i < paths.Length; i++)
        {
            string path = paths[i];
            if (!ShouldCheck(path)) continue;
            if (EditorUtility.DisplayCancelableProgressBar("Check Old Font References", path, (float)i / paths.Length))
            {
                return null;
            }
            foreach (string dependency in AssetDatabase.GetDependencies(path, false))
            {
                if (oldFontPaths.Contains(dependency)) references.Add($"{path} → {System.IO.Path.GetFileName(dependency)}");
            }
        }
        return references;
    }

    public List<string> FindDeletableFiles()
    {
        HashSet<string> keptSources = FindSourcesOfKeptFonts();
        List<string> files = new List<string>(oldFontPaths);
        foreach (string fontPath in oldFontPaths)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            string sourcePath = font != null ? AssetDatabase.GUIDToAssetPath(font.creationSettings.sourceFontFileGUID) : null;
            if (!string.IsNullOrEmpty(sourcePath) && !keptSources.Contains(sourcePath) && !files.Contains(sourcePath))
            {
                files.Add(sourcePath);
            }
        }
        files.Sort(StringComparer.Ordinal);
        return files;
    }

    public string Describe(List<string> references, List<string> deletable)
    {
        StringBuilder text = new StringBuilder();
        if (references.Count == 0)
        {
            text.AppendLine("CLEAN: nothing references the old fonts.");
            text.AppendLine();
            text.AppendLine($"These {deletable.Count} files can be moved to the Recycle Bin:");
        }
        else
        {
            text.AppendLine($"STILL REFERENCED by {references.Count} asset references. Run Step 3, or fix these by hand:");
            foreach (string line in references) text.AppendLine("  - " + line);
            text.AppendLine();
            text.AppendLine($"Once clean, these {deletable.Count} files can be removed:");
        }
        foreach (string file in deletable) text.AppendLine("  - " + file);
        text.AppendLine();
        text.AppendLine("Not checked: font paths written as text in C# scripts.");
        return text.ToString();
    }

    private bool ShouldCheck(string path)
    {
        if (!path.StartsWith("Assets/", StringComparison.Ordinal) || path == ignoredPath) return false;
        if (oldFontPaths.Contains(path)) return false;
        string extension = System.IO.Path.GetExtension(path);
        return Array.IndexOf(checkedExtensions, extension) >= 0;
    }

    private HashSet<string> FindSourcesOfKeptFonts()
    {
        HashSet<string> sources = new HashSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (oldFontPaths.Contains(path)) continue;
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null) continue;
            string source = AssetDatabase.GUIDToAssetPath(font.creationSettings.sourceFontFileGUID);
            if (!string.IsNullOrEmpty(source)) sources.Add(source);
        }
        return sources;
    }
}
