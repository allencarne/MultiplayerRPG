using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME tool: moves the attribute rows, map markers and HUD menu buttons in Prefab_Player onto the
/// shared tooltip. It points every StatRowUI and MapMarkerLayer at the TooltipPresenter, and gives
/// every InputLabel button a TooltipTrigger.
/// Create one with Create > Scriptable Objects > UI > Migration > Tooltip Sources Setup, press the
/// button, check it in Play Mode, then delete this Editor folder and the asset.
/// </summary>
/// <remarks>
/// The rows and the world map sit in nested prefabs (Attribute Panel, World Map), so their changes are
/// saved as overrides on Prefab_Player, where the presenter lives. The old StatTooltip, MapTooltip and
/// label objects stay in place, unused, until step 7. To go back for one part, clear its new field.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Migration/Tooltip Sources Setup")]
public class TooltipSourcesSetup : ScriptableObject
{
    private const string DialogTitle = "Tooltip Sources Setup";
    private const string LayerPath = "PlayerUI/Tooltip Layer";

    [SerializeField] private GameObject playerPrefab;

    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();

    // Called by Unity when the asset is created.
    private void Reset()
    {
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
    }

    public void Run()
    {
        List<string> report = new List<string>();
        if (EditorApplication.isPlayingOrWillChangePlaymode) report.Add("Exit Play Mode first.");
        else if (playerPrefab == null) report.Add("Assign the Player Prefab.");
        else WirePrefab(report);
        EditorUtility.DisplayDialog(DialogTitle, string.Join("\n", report), "OK");
    }

    private void WirePrefab(List<string> report)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform layer = root.transform.Find(LayerPath);
            TooltipPresenter presenter = layer != null ? layer.GetComponent<TooltipPresenter>() : null;
            if (presenter == null)
            {
                report.Add($"No TooltipPresenter on '{LayerPath}'. Nothing was changed.");
                return;
            }

            int changed = WireStatRows(root, presenter, report) + WireMapLayers(root, presenter, report) + WireMenuButtons(root, presenter, report);
            if (changed == 0)
            {
                report.Add("Everything was already wired. Nothing was changed.");
                return;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Saved {playerPrefab.name}." : $"FAILED to save {playerPrefab.name}. Nothing was changed.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private int WireStatRows(GameObject root, TooltipPresenter presenter, List<string> report)
    {
        int count = 0;
        foreach (StatRowUI row in root.GetComponentsInChildren<StatRowUI>(true))
        {
            if (SetIfEmpty(row, "presenter", presenter)) count++;
        }
        report.Add($"Attribute rows: {count} pointed at the presenter (expected 15).");
        return count;
    }

    private int WireMapLayers(GameObject root, TooltipPresenter presenter, List<string> report)
    {
        int count = 0;
        foreach (MapMarkerLayer mapLayer in root.GetComponentsInChildren<MapMarkerLayer>(true))
        {
            if (SetIfEmpty(mapLayer, "presenter", presenter)) count++;
        }
        report.Add($"Map marker layers: {count} pointed at the presenter (expected 3: world map and minimaps).");
        return count;
    }

    private int WireMenuButtons(GameObject root, TooltipPresenter presenter, List<string> report)
    {
        int count = 0;
        foreach (InputLabel label in root.GetComponentsInChildren<InputLabel>(true))
        {
            if (label.GetComponent<TooltipTrigger>() != null) continue;
            TooltipTrigger trigger = label.gameObject.AddComponent<TooltipTrigger>();
            SerializedObject triggerFields = new SerializedObject(trigger);
            writer.SetObject(triggerFields, "presenter", presenter);
            writer.SetObject(triggerFields, "source", label);
            triggerFields.ApplyModifiedPropertiesWithoutUndo();
            SetIfEmpty(label, "tooltipTrigger", trigger);
            count++;
        }
        report.Add($"Menu buttons: {count} given a TooltipTrigger (expected 7).");
        return count;
    }

    /// <returns>True if the field was empty and is now set.</returns>
    private bool SetIfEmpty(Component target, string field, Object value)
    {
        SerializedObject fields = new SerializedObject(target);
        SerializedProperty property = fields.FindProperty(field);
        if (property == null)
        {
            Debug.LogError($"{DialogTitle}: {target.GetType().Name} on '{target.name}' has no field '{field}'.", target);
            return false;
        }
        if (property.objectReferenceValue != null) return false;
        property.objectReferenceValue = value;
        fields.ApplyModifiedPropertiesWithoutUndo();
        // Rows and the world map are nested prefab instances: keep their change as an override.
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        return true;
    }
}
