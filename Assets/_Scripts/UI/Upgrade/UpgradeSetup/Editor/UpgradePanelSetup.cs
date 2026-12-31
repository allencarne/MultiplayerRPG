using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time migration to the new upgrade window. Rebuilds the player prefab's Upgrade Panel with the UI
/// kit, wires UpgradeUI, moves the upgrade materials onto it, points every inventory slot's right-click
/// Upgrade at the new UpgradeSlot, and points PlayerUI's upgrade first-selected at the close button.
/// Commit first; delete this folder once the panel is checked.
/// </summary>
[CreateAssetMenu(fileName = "Upgrade Panel Setup", menuName = "Scriptable Objects/UI/Upgrade Panel Setup")]
public class UpgradePanelSetup : ScriptableObject
{
    private const string DefaultPlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";

    [SerializeField] private GameObject playerPrefab;
    [SerializeField, TextArea(3, 20)] private string lastReport;

    public string LastReport => lastReport;

    public bool Run() => RunOnPrefab(false);

    /// <summary>The second step: item tooltip and removal, and cost tooltips, on the already-built window.</summary>
    public bool AddExtras() => RunOnPrefab(true);

    private bool RunOnPrefab(bool isExtras)
    {
        StringBuilder report = new StringBuilder();
        if (!TryLoadTheme(out UIThemeSettings settings, out UITheme theme, report) || !TryFindPrefab(out string path, report)) return Finish(report, false, isExtras);

        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements kit = new UIKitElements(settings, theme, writer);
        string missingKit = kit.FindMissingKitPrefab(UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName,
            UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.PanelInsetName, UIKitPrefabFactory.SlotName);
        if (missingKit != null)
        {
            report.AppendLine($"FAILED: the kit prefab '{missingKit}' is missing from {UIKitElements.KitFolder}.");
            return Finish(report, false, isExtras);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool isDone = isExtras ? AddExtras(root, settings, theme, writer, kit, report) : Migrate(root, settings, theme, writer, kit, report);
            if (isDone)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) report.AppendLine($"FAILED to save {path}.");
                isDone = saved;
            }
            return Finish(report, isDone, isExtras);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Migrate(GameObject root, UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, StringBuilder report)
    {
        UpgradeUI panel = root.GetComponentInChildren<UpgradeUI>(true);
        if (panel == null)
        {
            report.AppendLine($"FAILED: couldn't find the UpgradeUI in {root.name}.");
            return false;
        }
        if (panel.transform.Find(UpgradePanelShell.WindowObjectName) != null)
        {
            report.AppendLine("Stopped: the Upgrade Panel already has its new Window, so this has already run.");
            return false;
        }

        UpgradeSlot oldSlot = panel.GetComponentInChildren<UpgradeSlot>(true);
        Object[] oldMaterials = ReadOldMaterials(oldSlot);
        QuestInfoPanel questPanel = root.GetComponentInChildren<QuestInfoPanel>(true);
        NPCPortraitUI portraitSource = questPanel != null ? questPanel.GetComponentInChildren<NPCPortraitUI>(true) : null;

        UIPolishFactory polish = new UIPolishFactory(settings, theme, writer);
        UpgradePanelShell shell = new UpgradePanelShell(settings, theme, writer, kit, polish);
        (UpgradeSlot newSlot, GameObject firstSelected) = new UpgradePanelBuilder(settings, theme, writer, kit, polish, shell).Build(panel, portraitSource, oldMaterials, report);
        PointContextMenus(root, newSlot, writer, report);
        PointFirstSelected(root, firstSelected, writer, report);
        return true;
    }

    private bool AddExtras(GameObject root, UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, StringBuilder report)
    {
        UpgradeUI panel = root.GetComponentInChildren<UpgradeUI>(true);
        if (panel == null)
        {
            report.AppendLine($"FAILED: couldn't find the UpgradeUI in {root.name}.");
            return false;
        }
        UpgradePanelShell shell = new UpgradePanelShell(settings, theme, writer, kit, new UIPolishFactory(settings, theme, writer));
        return new UpgradePanelExtras(writer, kit, shell).Add(root, panel, report);
    }

    private Object[] ReadOldMaterials(UpgradeSlot oldSlot)
    {
        List<Object> materials = new List<Object>();
        if (oldSlot == null) return materials.ToArray();
        SerializedProperty list = new SerializedObject(oldSlot).FindProperty("collectables");
        if (list == null) return materials.ToArray();
        for (int i = 0; i < list.arraySize; i++) materials.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
        return materials.ToArray();
    }

    // Each inventory slot's right-click menu points at the old UpgradeSlot, which is now parked under Legacy.
    private void PointContextMenus(GameObject root, UpgradeSlot newSlot, SerializedFieldWriter writer, StringBuilder report)
    {
        int count = 0;
        foreach (ContextMenu menu in root.GetComponentsInChildren<ContextMenu>(true))
        {
            SerializedObject fields = new SerializedObject(menu);
            if (fields.FindProperty("upgradeSlot") == null) continue;
            writer.SetObject(fields, "upgradeSlot", newSlot);
            fields.ApplyModifiedPropertiesWithoutUndo();
            count++;
        }
        report.AppendLine(count > 0
            ? $"Pointed {count} inventory slots' Upgrade (right-click) at the new UpgradeSlot."
            : "WARNING: found no inventory right-click menus to point at the new UpgradeSlot.");
    }

    private void PointFirstSelected(GameObject root, GameObject firstSelected, SerializedFieldWriter writer, StringBuilder report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null || firstSelected == null)
        {
            report.AppendLine("WARNING: set PlayerUI's Upgradefirstselected to the upgrade window's close button by hand.");
            return;
        }
        SerializedObject fields = new SerializedObject(playerUI);
        writer.SetObject(fields, "upgradefirstselected", firstSelected);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerUI's upgrade first selected at the close button (for controllers; items come from the bags).");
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

    private bool Finish(StringBuilder report, bool isDone, bool isExtras)
    {
        if (isDone)
        {
            report.AppendLine();
            report.AppendLine(isExtras
                ? "Next: in Play Mode drag in a piece of equipment, hover it, the coin cost and the material, then click it to take it out."
                : "Next: open Prefab_Player and check the Upgrade Panel, then press Add Item Controls.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        string title = isExtras ? "Upgrade item controls" : "Upgrade panel";
        EditorUtility.DisplayDialog(isDone ? $"{title} added" : $"{title}: stopped", lastReport, "OK");
        return isDone;
    }
}
