using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME tool: deletes the old tooltip objects now that everything uses the shared tooltip.
/// Attribute Panel: the "Stat Tooltip". World Map: its map tooltip layer. Prefab_Player: the old
/// "ToolTip", the minimap's tooltip layer, and the "Input Label" under each HUD menu button.
/// Create one with Create > Scriptable Objects > UI > Migration > Tooltip Cleanup, press the button,
/// check it in Play Mode, then delete this Editor folder, its assets, and the old scripts.
/// </summary>
/// <remarks>
/// It finds objects by their old script (or, for menu labels, by name under an InputLabel), and never
/// deletes one holding part of the new tooltip. The nested prefabs are cleaned in their own assets first,
/// so Prefab_Player only removes what it owns. Each prefab is saved only if something was removed.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Migration/Tooltip Cleanup")]
public class TooltipCleanup : ScriptableObject
{
    private const string DialogTitle = "Tooltip Cleanup";
    private const string MenuLabelName = "Input Label";

    [SerializeField] private GameObject attributePanelPrefab;
    [SerializeField] private GameObject worldMapPrefab;
    [SerializeField] private GameObject playerPrefab;

    // Called by Unity when the asset is created.
    private void Reset()
    {
        attributePanelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Menus/Attribute Panel.prefab");
        worldMapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Menus/World Map.prefab");
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
    }

    public void Run()
    {
        List<string> report = new List<string>();
        if (EditorApplication.isPlayingOrWillChangePlaymode) report.Add("Exit Play Mode first.");
        else if (attributePanelPrefab == null || worldMapPrefab == null || playerPrefab == null) report.Add("Assign all three prefabs.");
        else
        {
            Clean(attributePanelPrefab, report, root => RemoveHosts<StatTooltip>(root, "Stat tooltips", 1, report));
            Clean(worldMapPrefab, report, root => RemoveHosts<MapTooltip>(root, "World map tooltip layers", 1, report));
            Clean(playerPrefab, report, root =>
                RemoveHosts<ToolTip>(root, "Old item tooltips", 1, report)
                + RemoveHosts<MapTooltip>(root, "Minimap tooltip layers", 1, report)
                + RemoveMenuLabels(root, report));
        }
        EditorUtility.DisplayDialog(DialogTitle, string.Join("\n", report), "OK");
    }

    private void Clean(GameObject prefab, List<string> report, System.Func<GameObject, int> removeFrom)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (removeFrom(root) == 0) return;
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"  Saved {prefab.name}." : $"  FAILED to save {prefab.name}; it is unchanged.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Each old tooltip script sits on an object of its own, which goes with it.
    private int RemoveHosts<T>(GameObject root, string label, int expected, List<string> report) where T : Component
    {
        int count = 0;
        foreach (T old in root.GetComponentsInChildren<T>(true))
        {
            if (TryRemove(old.gameObject, report)) count++;
        }
        report.Add($"{label}: {count} removed (expected {expected}).");
        return count;
    }

    private int RemoveMenuLabels(GameObject root, List<string> report)
    {
        int count = 0;
        foreach (InputLabel button in root.GetComponentsInChildren<InputLabel>(true))
        {
            Transform label = button.transform.Find(MenuLabelName);
            if (label != null && TryRemove(label.gameObject, report)) count++;
        }
        report.Add($"Menu button labels: {count} removed (expected 7).");
        return count;
    }

    private bool TryRemove(GameObject target, List<string> report)
    {
        if (target.GetComponentInChildren<TooltipPresenter>(true) != null || target.GetComponentInChildren<TooltipView>(true) != null)
        {
            report.Add($"  Kept '{target.name}': it holds part of the new tooltip.");
            return false;
        }
        // An object from a nested prefab is cleaned in that prefab, unless it's the whole nested prefab.
        if (PrefabUtility.IsPartOfPrefabInstance(target) && !PrefabUtility.IsOutermostPrefabInstanceRoot(target))
        {
            report.Add($"  Kept '{target.name}': it's inside a nested prefab, clean it there.");
            return false;
        }
        DestroyImmediate(target);
        return true;
    }
}
