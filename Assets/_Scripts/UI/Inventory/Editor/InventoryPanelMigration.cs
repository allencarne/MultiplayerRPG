using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// ONE-TIME editor tool. Moves the player's Inventory panel to the UI kit and theme:
/// restyles the two slot prefabs, then rebuilds the panel inside Prefab_Player around its existing
/// sections, slots and buttons, so every reference and click listener stays as it was.
/// Delete this asset and the Inventory/Editor folder once the panel is checked.
/// </summary>
/// <remarks>
/// It edits and saves prefab assets directly, which Edit > Undo can't reverse: commit to git first.
/// An Inspector button is used instead of a [MenuItem] because MenuItem needs a static method.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Inventory Panel Migration")]
public class InventoryPanelMigration : ScriptableObject
{
    private const string DialogTitle = "Inventory Panel Migration";

    [SerializeField] private UIThemeSettings themeSettings;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject inventorySlotPrefab;
    [SerializeField] private GameObject equipmentSlotPrefab;

    private readonly string[] requiredKitPrefabs = { UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextSmallName };

    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
        inventorySlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Slots/Prefab_UI_Inventory_Slot.prefab");
        equipmentSlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Slots/Prefab_UI_EquipmentSlot.prefab");
    }

    public void Migrate()
    {
        if (!CanMigrate(out string problem))
        {
            Show(problem);
            return;
        }

        if (!EditorUtility.DisplayDialog(DialogTitle,
                $"This edits and saves {playerPrefab.name}, {inventorySlotPrefab.name} and {equipmentSlotPrefab.name}.\n\n" +
                "Edit > Undo can't reverse it. Commit your work to git first.\n\nContinue?", "Migrate", "Cancel"))
        {
            return;
        }

        List<string> report = new List<string>();
        SerializedFieldWriter writer = new SerializedFieldWriter();
        InventoryPanelElements ui = new InventoryPanelElements(themeSettings, themeSettings.DefaultTheme, writer);
        UIPolishFactory polish = new UIPolishFactory(themeSettings, themeSettings.DefaultTheme, writer);
        InventorySlotRestyler slots = new InventorySlotRestyler(ui, polish, writer, report);

        if (!TryCheckPanel(out problem))
        {
            Show(problem);
            return;
        }

        // Slot prefabs first, so the player prefab's slot instances pick the changes up when it loads.
        slots.RestyleInventorySlotPrefab(inventorySlotPrefab);
        slots.RestyleEquipmentSlotPrefab(equipmentSlotPrefab);
        MigratePlayerPrefab(ui, polish, slots, writer, report);

        report.Insert(0, "Done. Check the panel in Play Mode, then commit.\n");
        Show(string.Join("\n", report));
    }

    private void MigratePlayerPrefab(InventoryPanelElements ui, UIPolishFactory polish, InventorySlotRestyler slots,
        SerializedFieldWriter writer, List<string> report)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            InventoryPanelParts parts = new InventoryPanelParts();
            if (!parts.TryRead(root, out string problem))
            {
                report.Add("FAILED: " + problem + " The player prefab was not changed.");
                return;
            }

            new InventoryPanelBuilder(ui, polish, writer, report).Build(parts);
            foreach (ConsumableSlot consumable in parts.ConsumableSlots) slots.RestyleConsumableSlot(consumable);

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Rebuilt the Inventory panel in {playerPrefab.name}." : $"FAILED to save {playerPrefab.name}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Read-only pass, so nothing is saved (not even the slot prefabs) if the panel isn't what this expects.
    private bool TryCheckPanel(out string problem)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(playerPrefab));
        try
        {
            InventoryPanelParts parts = new InventoryPanelParts();
            if (!parts.TryRead(root, out problem)) return false;
            if (parts.Root.Find(InventoryPanelBuilder.WindowName) != null)
            {
                problem = "The Inventory panel already has a 'Window': it looks migrated already. Nothing was changed.";
                return false;
            }
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool CanMigrate(out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (PrefabStageUtility.GetCurrentPrefabStage() != null) problem = "Close Prefab Mode first (save or discard your changes).";
        else if (themeSettings == null || themeSettings.DefaultTheme == null) problem = "Assign SO_UIThemeSettings (with a Default Theme).";
        else if (playerPrefab == null || inventorySlotPrefab == null || equipmentSlotPrefab == null)
            problem = "Assign the player prefab and the two slot prefabs.";
        else if (FindMissingKitPrefab() is string missing)
            problem = $"The UI kit prefab '{missing}' is missing. Run 'Build UI Kit' on the UI Kit Builder first.";
        return problem == null;
    }

    private string FindMissingKitPrefab()
    {
        foreach (string prefabName in requiredKitPrefabs)
        {
            string path = InventoryPanelElements.KitFolder + "/" + prefabName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return prefabName;
        }
        return null;
    }

    private void Show(string message) => EditorUtility.DisplayDialog(DialogTitle, message, "OK");
}
