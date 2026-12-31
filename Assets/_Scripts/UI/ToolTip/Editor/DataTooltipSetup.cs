using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME tool: switches Player's ShowToolTip, ShowSkillToolTip and ShowTextToolTip to the new
/// tooltip. It adds a DataTooltipSource to PlayerUI/Tooltip Layer in Prefab_Player and points Player at it.
/// Create one with Create > Scriptable Objects > UI > Migration > Data Tooltip Setup, press the button,
/// check it in Play Mode, then delete this Editor folder and the asset.
/// </summary>
/// <remarks>
/// It copies the PlayerStats and RichTextTheme from the old ToolTip, so item and skill text use the
/// same assets as before. The old ToolTip object stays in place, unused, until it's removed in step 7.
/// To go back to the old tooltip, clear Player's Tooltips field.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Migration/Data Tooltip Setup")]
public class DataTooltipSetup : ScriptableObject
{
    private const string DialogTitle = "Data Tooltip Setup";
    private const string LayerPath = "PlayerUI/Tooltip Layer";

    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private UIThemeSettings themeSettings;

    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();

    // Called by Unity when the asset is created.
    private void Reset()
    {
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
    }

    public void Run()
    {
        List<string> report = new List<string>();
        if (CanRun(report)) WirePrefab(report);
        EditorUtility.DisplayDialog(DialogTitle, string.Join("\n", report), "OK");
    }

    private bool CanRun(List<string> report)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) report.Add("Exit Play Mode first.");
        else if (playerPrefab == null) report.Add("Assign the Player Prefab.");
        else if (themeSettings == null) report.Add("Assign the UI Theme Settings.");
        return report.Count == 0;
    }

    private void WirePrefab(List<string> report)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!TryWire(root, report)) return;
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Saved {playerPrefab.name}." : $"FAILED to save {playerPrefab.name}. Nothing was changed.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool TryWire(GameObject root, List<string> report)
    {
        Transform layer = root.transform.Find(LayerPath);
        TooltipPresenter presenter = layer != null ? layer.GetComponent<TooltipPresenter>() : null;
        Player player = root.GetComponentInChildren<Player>(true);
        ToolTip oldTooltip = root.GetComponentInChildren<ToolTip>(true);

        if (presenter == null) return Refuse(report, $"No TooltipPresenter on '{LayerPath}'. Run the Tooltip Layer Setup first.");
        if (player == null) return Refuse(report, "No Player component in the prefab.");
        if (layer.GetComponent<DataTooltipSource>() != null) return Refuse(report, $"'{LayerPath}' already has a DataTooltipSource.");

        SerializedObject oldFields = oldTooltip != null ? new SerializedObject(oldTooltip) : null;
        Object stats = oldFields?.FindProperty("stats")?.objectReferenceValue;
        Object palette = oldFields?.FindProperty("palette")?.objectReferenceValue;

        DataTooltipSource source = layer.gameObject.AddComponent<DataTooltipSource>();
        SerializedObject fields = new SerializedObject(source);
        writer.SetObject(fields, "themeSettings", themeSettings);
        writer.SetObject(fields, "presenter", presenter);
        writer.SetObject(fields, "stats", stats);
        writer.SetObject(fields, "palette", palette);
        fields.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject playerFields = new SerializedObject(player);
        writer.SetObject(playerFields, "tooltips", source);
        playerFields.ApplyModifiedPropertiesWithoutUndo();

        report.Add($"Added a DataTooltipSource to '{LayerPath}' and set Player's Tooltips field to it.");
        report.Add(stats != null ? $"Stats: {stats.name} (from the old ToolTip)." : "WARNING: no PlayerStats found on the old ToolTip. Assign it by hand.");
        report.Add(palette != null ? $"Rich text: {palette.name} (from the old ToolTip)." : "WARNING: no RichTextTheme found on the old ToolTip. Assign it by hand.");
        report.Add("The old ToolTip object is untouched and now unused.");
        return true;
    }

    private bool Refuse(List<string> report, string reason)
    {
        report.Add(reason + " Nothing was changed.");
        return false;
    }
}
