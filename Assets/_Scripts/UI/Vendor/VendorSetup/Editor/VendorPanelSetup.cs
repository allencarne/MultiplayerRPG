using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time migration to the new vendor window. Rebuilds the player prefab's Vendor Panel with the UI
/// kit, wires VendorInfoPanel, and points PlayerUI's vendor first-selected at the first item row.
/// Commit first; delete this folder once the panel is checked.
/// </summary>
[CreateAssetMenu(fileName = "Vendor Panel Setup", menuName = "Scriptable Objects/UI/Vendor Panel Setup")]
public class VendorPanelSetup : ScriptableObject
{
    private const string DefaultPlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";

    [SerializeField] private GameObject playerPrefab;
    [SerializeField, TextArea(3, 20)] private string lastReport;

    public string LastReport => lastReport;

    public bool Run()
    {
        StringBuilder report = new StringBuilder();
        if (!TryLoadTheme(out UIThemeSettings settings, out UITheme theme, report) || !TryFindPrefab(out string path, report)) return Finish(report, false);

        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements kit = new UIKitElements(settings, theme, writer);
        string missingKit = kit.FindMissingKitPrefab(UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName,
            UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.PanelName, UIKitPrefabFactory.PanelInsetName, UIKitPrefabFactory.SlotName);
        if (missingKit != null)
        {
            report.AppendLine($"FAILED: the kit prefab '{missingKit}' is missing from {UIKitElements.KitFolder}.");
            return Finish(report, false);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool isDone = Migrate(root, settings, theme, writer, kit, report);
            if (isDone)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) report.AppendLine($"FAILED to save {path}.");
                isDone = saved;
            }
            return Finish(report, isDone);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Migrate(GameObject root, UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, StringBuilder report)
    {
        VendorInfoPanel panel = root.GetComponentInChildren<VendorInfoPanel>(true);
        if (panel == null)
        {
            report.AppendLine($"FAILED: couldn't find the VendorInfoPanel in {root.name}.");
            return false;
        }
        if (panel.transform.Find(VendorPanelShell.WindowObjectName) != null)
        {
            report.AppendLine("Stopped: the Vendor Panel already has its new Window, so this has already run.");
            return false;
        }

        QuestInfoPanel questPanel = root.GetComponentInChildren<QuestInfoPanel>(true);
        NPCPortraitUI portraitSource = questPanel != null ? questPanel.GetComponentInChildren<NPCPortraitUI>(true) : null;

        UIPolishFactory polish = new UIPolishFactory(settings, theme, writer);
        VendorPanelShell shell = new VendorPanelShell(settings, theme, writer, kit, polish);
        GameObject firstRow = new VendorPanelBuilder(settings, theme, writer, kit, polish, shell).Build(panel, portraitSource, report);
        PointFirstSelected(root, firstRow, writer, report);
        return true;
    }

    private void PointFirstSelected(GameObject root, GameObject firstRow, SerializedFieldWriter writer, StringBuilder report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null)
        {
            report.AppendLine("WARNING: no PlayerUI found: set its Vendor First Selected to the first item row by hand.");
            return;
        }
        SerializedObject fields = new SerializedObject(playerUI);
        writer.SetObject(fields, "vendorFirstSelected", firstRow);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerUI's vendor first selected at the first item row (for controllers).");
    }

    private bool TryLoadTheme(out UIThemeSettings settings, out UITheme theme, StringBuilder report)
    {
        settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        theme = settings != null ? settings.DefaultTheme : null;
        if (theme != null) return true;
        report.AppendLine($"FAILED: no UI theme at {UIKitThemeAssetFactory.SettingsPath}.");
        return false;
    }

    private bool TryFindPrefab(out string path, StringBuilder report)
    {
        if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultPlayerPrefabPath);
        path = playerPrefab != null ? AssetDatabase.GetAssetPath(playerPrefab) : null;
        if (!string.IsNullOrEmpty(path)) return true;
        report.AppendLine($"FAILED: set the player prefab (expected at {DefaultPlayerPrefabPath}).");
        return false;
    }

    private bool Finish(StringBuilder report, bool isDone)
    {
        if (isDone)
        {
            report.AppendLine();
            report.AppendLine("Next: open Prefab_Player and check the Vendor Panel, then in Play Mode buy something, try one you can't afford, and drag an item onto the window to sell it.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(isDone ? "Vendor panel migrated" : "Vendor migration stopped", lastReport, "OK");
        return isDone;
    }
}
