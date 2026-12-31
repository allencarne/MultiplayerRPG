using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Removes the old map's leftovers. It keeps any object that something staying behind still points at,
/// and trashes no asset that a prefab, scene or asset staying behind still uses (an old script still on
/// an object would turn into a "missing script"). Assets go to the Recycle Bin.
/// </summary>
public class MapCleaner
{
    private const string LegacyName = "Legacy UI (old, disabled)";
    private const string OldWorldCanvas = "Canvas_WorldSpace";
    private const string AssetUserFilter = "t:Prefab t:Scene t:ScriptableObject t:Material t:AnimatorController";
    private readonly string[] oldPlayerChildren = { "Map Camera (old, disabled)", "MapIcon (old, disabled)", "Map Camera", "MapIcon" };
    private readonly string[] oldIconNames = { "MapIcon", "MapIcon (old, disabled)" };

    private readonly List<string> report;
    private readonly List<MapCleanupLink> links = new List<MapCleanupLink>();
    private bool isDryRun;
    private bool hasSkipped;

    public MapCleaner(List<string> report) => this.report = report;

    /// <param name="dryRun">True to only list what would happen.</param>
    public bool Clean(MapCleanup setup, bool dryRun)
    {
        isDryRun = dryRun;
        hasSkipped = false;
        if (setup.PlayerPrefab != null) EditPrefab(setup.PlayerPrefab, CleanPlayer);
        foreach (GameObject prefab in setup.IconPrefabs)
        {
            if (prefab != null) EditPrefab(prefab, CleanIcon);
        }
        CleanScenes();
        if (hasSkipped)
        {
            report.Add("STOPPED before trashing assets: something above is still in use. Fix it, then press Clean Up again.");
            return false;
        }
        return TrashAssets(setup.AssetsToTrash);
    }

    private string Verb => isDryRun ? "Would remove" : "Removed";

    private void EditPrefab(GameObject prefab, System.Func<GameObject, bool> clean)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool hasChanged = clean(root);
            if (hasChanged && !isDryRun) PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool CleanPlayer(GameObject root)
    {
        List<Transform> targets = new List<Transform>();
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == LegacyName) targets.Add(child);
        }
        foreach (string childName in oldPlayerChildren)
        {
            Transform child = root.transform.Find(childName);
            if (child != null && !targets.Contains(child) && IsOldCameraPart(child)) targets.Add(child);
        }
        if (targets.Count == 0) report.Add($"{root.name}: nothing old left.");
        return RemoveAll(new[] { root }, root.name, targets, false);
    }

    // Only the bare camera or sprite the old minimap used, never something that's grown other parts.
    private bool IsOldCameraPart(Transform child) => child.childCount == 0 &&
        (child.GetComponent<Camera>() != null || child.GetComponent<SpriteRenderer>() != null) &&
        child.GetComponents<Component>().Length <= 3;

    private bool CleanIcon(GameObject root)
    {
        List<Transform> targets = new List<Transform>();
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child == root.transform || System.Array.IndexOf(oldIconNames, child.name) < 0) continue;
            if (child.childCount == 0 && child.GetComponents<Component>().Length == 2 && child.GetComponent<SpriteRenderer>() != null) targets.Add(child);
            else report.Add($"Left '{PathOf(child)}' in {root.name}: it has more than the old icon sprite.");
        }
        return RemoveAll(new[] { root }, root.name, targets, false);
    }

    // The old area labels in the world; the map's Area markers replaced them.
    private void CleanScenes()
    {
        bool isFound = false;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            GameObject[] roots = scene.GetRootGameObjects();
            List<Transform> targets = new List<Transform>();
            foreach (GameObject sceneRoot in roots)
            {
                if (sceneRoot.name == OldWorldCanvas) targets.Add(sceneRoot.transform);
            }
            if (targets.Count == 0) continue;
            isFound = true;
            if (RemoveAll(roots, scene.name, targets, true) && !isDryRun)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                report.Add($"SAVE THE {scene.name} SCENE (Ctrl+S) to keep that.");
            }
        }
        if (!isFound) report.Add($"No '{OldWorldCanvas}' in the open scenes (open the Beach scene first if it's still there).");
    }

    /// <summary>Removes each target that nothing staying behind points into. Links between targets don't count.</summary>
    private bool RemoveAll(GameObject[] roots, string ownerName, List<Transform> targets, bool isSceneObject)
    {
        if (targets.Count == 0) return false;
        CollectLinks(roots);
        List<Transform> removable = new List<Transform>();
        foreach (Transform target in targets)
        {
            string user = FindUserOutside(target, targets);
            if (user == null)
            {
                removable.Add(target);
                continue;
            }
            hasSkipped = true;
            report.Add($"KEPT '{PathOf(target)}' in {ownerName}: {user} still points into it.");
        }
        foreach (Transform target in removable)
        {
            report.Add($"{Verb} '{PathOf(target)}' from {ownerName}.");
            if (isDryRun) continue;
            if (isSceneObject) Undo.DestroyObjectImmediate(target.gameObject);
            else Object.DestroyImmediate(target.gameObject);
        }
        return removable.Count > 0;
    }

    private string FindUserOutside(Transform target, List<Transform> targets)
    {
        foreach (MapCleanupLink link in links)
        {
            if (IsInside(link.Owner, targets)) continue; // Going away too.
            if (link.PointedAt.IsChildOf(target)) return link.Description;
        }
        return null;
    }

    private bool IsInside(Transform transform, List<Transform> targets)
    {
        foreach (Transform target in targets)
        {
            if (transform.IsChildOf(target)) return true;
        }
        return false;
    }

    // Every object link under the roots, read once. Transforms are skipped: a parent always lists its children.
    private void CollectLinks(GameObject[] roots)
    {
        links.Clear();
        foreach (GameObject root in roots)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform) continue;
                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Transform pointedAt = ToTransform(property.objectReferenceValue);
                    if (pointedAt == null || pointedAt == component.transform) continue;
                    links.Add(new MapCleanupLink(component.transform, pointedAt,
                        $"{component.GetType().Name} on '{PathOf(component.transform)}' ({property.displayName})"));
                }
            }
        }
    }

    private Transform ToTransform(Object value)
    {
        if (value is Component component) return component.transform;
        return value is GameObject gameObject ? gameObject.transform : null;
    }

    private bool TrashAssets(string[] paths)
    {
        List<string> existing = new List<string>();
        foreach (string path in paths)
        {
            if (!string.IsNullOrEmpty(path) && (AssetDatabase.LoadMainAssetAtPath(path) != null || AssetDatabase.IsValidFolder(path))) existing.Add(path);
        }
        if (existing.Count == 0)
        {
            report.Add("No old assets left to trash.");
            return true;
        }
        if (isDryRun)
        {
            report.Add($"Would move {existing.Count} assets to the Recycle Bin (if nothing still uses them):\n- " + string.Join("\n- ", existing));
            return true;
        }
        List<string> stillUsed = FindAssetsStillInUse(existing);
        if (stillUsed.Count > 0)
        {
            report.Add("STOPPED before trashing assets: these are still in use, so nothing was trashed.\n- " + string.Join("\n- ", stillUsed));
            return false;
        }
        List<string> failed = new List<string>();
        AssetDatabase.MoveAssetsToTrash(existing.ToArray(), failed);
        report.Add($"Moved {existing.Count - failed.Count} assets to the Recycle Bin:\n- " + string.Join("\n- ", existing));
        if (failed.Count > 0) report.Add("Couldn't trash:\n- " + string.Join("\n- ", failed));
        return failed.Count == 0;
    }

    // Reads the saved files, so run it after the prefabs are saved. Unsaved scene edits aren't seen.
    private List<string> FindAssetsStillInUse(List<string> trashPaths)
    {
        HashSet<string> going = ExpandFolders(trashPaths);
        List<string> stillUsed = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets(AssetUserFilter, new[] { "Assets" }))
        {
            string userPath = AssetDatabase.GUIDToAssetPath(guid);
            if (going.Contains(userPath)) continue;
            foreach (string dependency in AssetDatabase.GetDependencies(userPath, false))
            {
                if (dependency != userPath && going.Contains(dependency)) stillUsed.Add($"{dependency}  (used by {userPath})");
            }
        }
        return stillUsed;
    }

    private HashSet<string> ExpandFolders(List<string> paths)
    {
        HashSet<string> expanded = new HashSet<string>();
        foreach (string path in paths)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                expanded.Add(path);
                continue;
            }
            foreach (string guid in AssetDatabase.FindAssets("", new[] { path })) expanded.Add(AssetDatabase.GUIDToAssetPath(guid));
        }
        return expanded;
    }

    private string PathOf(Transform transform)
    {
        string path = transform.name;
        for (Transform parent = transform.parent; parent != null && parent.parent != null; parent = parent.parent) path = parent.name + "/" + path;
        return path;
    }
}
