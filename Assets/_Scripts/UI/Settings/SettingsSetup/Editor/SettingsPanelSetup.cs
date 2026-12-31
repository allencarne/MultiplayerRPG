using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time migration to the new settings window. Creates the starting settings assets, rebuilds the
/// player prefab's Settings Panel with the UI kit, and points PlayerUI's settings first-selected at the
/// first tab. Commit first; delete this folder once the panel is checked.
/// </summary>
[CreateAssetMenu(fileName = "Settings Panel Setup", menuName = "Scriptable Objects/UI/Settings Panel Setup")]
public class SettingsPanelSetup : ScriptableObject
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
            UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.PanelInsetName, UIKitPrefabFactory.DividerName, UIKitPrefabFactory.TabName,
            UIKitPrefabFactory.SliderName, UIKitPrefabFactory.ToggleName, UIKitPrefabFactory.StepperName);
        if (missingKit != null)
        {
            report.AppendLine($"FAILED: the kit prefab '{missingKit}' is missing from {UIKitElements.KitFolder}.");
            report.AppendLine("Select the UI Kit Builder asset and press Build UI Kit first: it adds the new slider, toggle and stepper and keeps everything else.");
            return Finish(report, false);
        }

        SettingsCategory[] categories = new SettingsAssetFactory(writer, report).Build();
        AssetDatabase.SaveAssets();

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool isDone = Migrate(root, categories, settings, theme, writer, kit, report);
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

    private bool Migrate(GameObject root, SettingsCategory[] categories, UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, StringBuilder report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null)
        {
            report.AppendLine($"FAILED: couldn't find the PlayerUI in {root.name}.");
            return false;
        }
        SerializedObject playerUIFields = new SerializedObject(playerUI);
        GameObject panelObject = playerUIFields.FindProperty("settingsPanel").objectReferenceValue as GameObject;
        if (panelObject == null)
        {
            report.AppendLine("FAILED: PlayerUI's Settings Panel isn't set.");
            return false;
        }
        if (panelObject.transform.Find(SettingsPanelShell.WindowObjectName) != null)
        {
            report.AppendLine("Stopped: the Settings Panel already has its new Window, so this has already run.");
            return false;
        }

        UIPolishFactory polish = new UIPolishFactory(settings, theme, writer);
        SettingsPanelShell shell = new SettingsPanelShell(settings, theme, writer, kit, polish);
        GameObject firstTab = new SettingsPanelBuilder(settings, theme, writer, kit, polish, shell).Build((RectTransform)panelObject.transform, categories, report);

        writer.SetObject(playerUIFields, "settingsfirstselected", firstTab);
        playerUIFields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerUI's settings first selected at the first tab (for controllers).");
        return true;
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
            report.AppendLine("Next: open Prefab_Player and check the Settings Panel, then in Play Mode open it (Escape), switch tabs, move a slider, close and reopen to see it kept, and try Restore Defaults.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(isDone ? "Settings panel migrated" : "Settings migration stopped", lastReport, "OK");
        return isDone;
    }
}
