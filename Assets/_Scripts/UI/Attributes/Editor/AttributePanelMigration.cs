using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// ONE-TIME editor tool. Moves the player's Attribute panel to the UI kit and theme:
/// creates a StatDefinition per stat (from the old rows' icons, names and colours) and a StatCatalog,
/// builds the stat row prefab, then rebuilds the panel inside Prefab_Player and wires it up.
/// Delete this asset and the Attributes/Editor folder once the panel is checked.
/// </summary>
/// <remarks>
/// It creates assets and saves the player prefab, which Edit > Undo can't reverse: commit to git first.
/// An Inspector button is used instead of a [MenuItem] because MenuItem needs a static method.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Attribute Panel Migration")]
public class AttributePanelMigration : ScriptableObject
{
    private const string DialogTitle = "Attribute Panel Migration";

    [SerializeField] private UIThemeSettings themeSettings;
    [SerializeField] private GameObject playerPrefab;

    private readonly string[] requiredKitPrefabs =
    {
        UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName,
        UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.SlotName, UIKitPrefabFactory.PanelName,
        UIKitPrefabFactory.DividerName
    };

    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
    }

    public void Migrate()
    {
        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements ui = themeSettings != null ? new UIKitElements(themeSettings, themeSettings.DefaultTheme, writer) : null;
        if (!CanMigrate(ui, out string problem) || !TryReadPanel(out List<LegacyStatRow> legacyRows, out problem))
        {
            Show(problem);
            return;
        }

        if (!EditorUtility.DisplayDialog(DialogTitle,
                $"This creates stat definition assets, a stat catalog and a stat row prefab, then edits and saves {playerPrefab.name}.\n\n" +
                "Edit > Undo can't reverse it. Commit your work to git first.\n\nContinue?", "Migrate", "Cancel"))
        {
            return;
        }

        List<string> report = new List<string>();
        UIPolishFactory polish = new UIPolishFactory(themeSettings, themeSettings.DefaultTheme, writer);
        StatCatalog catalog = new StatDefinitionFactory(writer, report).CreateAll(legacyRows);
        AssetDatabase.SaveAssets();
        GameObject rowPrefab = new StatRowPrefabBuilder(ui, polish, writer, report).LoadOrBuild();
        if (rowPrefab != null) MigratePlayerPrefab(ui, polish, writer, catalog, rowPrefab, report);

        report.Insert(0, "Done. Check the panel in Play Mode, then commit.\n");
        Show(string.Join("\n", report));
    }

    private void MigratePlayerPrefab(UIKitElements ui, UIPolishFactory polish, SerializedFieldWriter writer,
        StatCatalog catalog, GameObject rowPrefab, List<string> report)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            AttributePanelParts parts = new AttributePanelParts();
            if (!parts.TryRead(root, out string problem))
            {
                report.Add("FAILED: " + problem + " The player prefab was not changed.");
                return;
            }

            new AttributePanelBuilder(ui, polish, writer, report).Build(parts, catalog, rowPrefab);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Rebuilt the Attribute panel in {playerPrefab.name}." : $"FAILED to save {playerPrefab.name}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Read-only pass, so nothing is created or saved if the panel isn't what this expects.
    private bool TryReadPanel(out List<LegacyStatRow> legacyRows, out string problem)
    {
        legacyRows = null;
        GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(playerPrefab));
        try
        {
            AttributePanelParts parts = new AttributePanelParts();
            if (!parts.TryRead(root, out problem)) return false;
            if (parts.Root.Find(AttributePanelBuilder.WindowName) != null)
            {
                problem = "The Attribute panel already has a 'Window': it looks migrated already. Nothing was changed.";
                return false;
            }
            legacyRows = new List<LegacyStatRow>(parts.LegacyRows);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool CanMigrate(UIKitElements ui, out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (PrefabStageUtility.GetCurrentPrefabStage() != null) problem = "Close Prefab Mode first (save or discard your changes).";
        else if (ui == null || themeSettings.DefaultTheme == null) problem = "Assign SO_UIThemeSettings (with a Default Theme).";
        else if (playerPrefab == null) problem = "Assign the player prefab.";
        else if (ui.FindMissingKitPrefab(requiredKitPrefabs) is string missing)
            problem = $"The UI kit prefab '{missing}' is missing. Run 'Build UI Kit' on the UI Kit Builder first.";
        return problem == null;
    }

    private void Show(string message) => EditorUtility.DisplayDialog(DialogTitle, message, "OK");
}
