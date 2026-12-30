using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time migration to the new Skill panel. Makes the class assets and frame sprites, adds
/// PlayerSkillLoadout to the player prefab and wires it, and rebuilds the "Skill Panel" object.
/// Commit first; delete this folder once the panel is checked.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Skill Panel Migration")]
public class SkillPanelMigration : ScriptableObject
{
    private const string DefaultPlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string SkillPanelName = "Skill Panel";
    private const string TalentBorderPath = "Assets/Art/Misc/Borders/Passive_Border.png";
    private const string TalentOutlinePath = "Assets/Art/Misc/Borders/Passive_Border_Transparent.png";

    [SerializeField] private GameObject playerPrefab;
    [SerializeField, TextArea(3, 20)] private string lastReport;

    public string LastReport => lastReport;

    private delegate bool PrefabStep(GameObject root, SkillPanelBuilder builder, SerializedFieldWriter writer, StringBuilder report);

    public void Run() => Execute(Migrate);

    /// <summary>Deletes the panel's Window and builds it again with the current layout. Changes made by hand inside the Window are lost.</summary>
    public void RebuildPanel() => Execute(Rebuild);

    private void Execute(PrefabStep step)
    {
        StringBuilder report = new StringBuilder();
        if (!TryLoadTheme(out UIThemeSettings settings, out UITheme theme, report) || !TryFindPrefab(out string path, report))
        {
            Finish(report, false);
            return;
        }

        SerializedFieldWriter writer = new SerializedFieldWriter();
        SkillPanelBuilder builder = new SkillPanelBuilder(settings, theme, writer);
        string missingKit = builder.FindMissingKitPrefab();
        if (missingKit != null)
        {
            report.AppendLine($"FAILED: the kit prefab '{missingKit}' is missing from {UIKitElements.KitFolder}.");
            Finish(report, false);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool isDone = step(root, builder, writer, report);
            if (isDone)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) report.AppendLine($"FAILED to save {path}.");
                isDone = saved;
            }
            AssetDatabase.SaveAssets();
            Finish(report, isDone);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Migrate(GameObject root, SkillPanelBuilder builder, SerializedFieldWriter writer, StringBuilder report)
    {
        SkillPanelUI panel = FindPanel(root);
        if (panel == null)
        {
            report.AppendLine($"FAILED: no '{SkillPanelName}' with SkillPanelUI in {root.name}.");
            return false;
        }
        if (panel.transform.Find(SkillPanelBuilder.WindowObjectName) != null)
        {
            report.AppendLine("Stopped: the Skill panel already has its new Window, so this has already run.");
            return false;
        }

        PlayerSkillWiring wiring = new PlayerSkillWiring(writer);
        ClassSkillSelector selector = root.GetComponentInChildren<ClassSkillSelector>(true);
        Sprite[] icons = wiring.FindClassIcons(root, report);
        ClassCatalog catalog = new ClassDefinitionFactory(writer).CreateOrLoad(
            playerClass => selector != null ? selector.GetSet(playerClass) : null, icons, report);


        PlayerSkillLoadout loadout = wiring.AddLoadout(root, catalog, report);
        if (loadout == null) return false;
        wiring.WireLoadout(root, loadout, report);
        wiring.RemoveSelectors(root, report);

        GameObject emblem = builder.Build(panel, loadout, root.GetComponent<PlayerStats>(), root.GetComponent<Player>(), LoadTalentShape(report), report);
        PointFirstSelected(root, emblem, writer, report);
        return true;
    }

    private bool Rebuild(GameObject root, SkillPanelBuilder builder, SerializedFieldWriter writer, StringBuilder report)
    {
        SkillPanelUI panel = FindPanel(root);
        PlayerSkillLoadout loadout = root.GetComponent<PlayerSkillLoadout>();
        if (panel == null || loadout == null)
        {
            report.AppendLine("FAILED: run Migrate Skill Panel first (no Skill Panel or PlayerSkillLoadout found).");
            return false;
        }

        Transform oldWindow = panel.transform.Find(SkillPanelBuilder.WindowObjectName);
        if (oldWindow != null)
        {
            Object.DestroyImmediate(oldWindow.gameObject);
            report.AppendLine("Deleted the old Window.");
        }

        GameObject emblem = builder.Build(panel, loadout, root.GetComponent<PlayerStats>(), root.GetComponent<Player>(), LoadTalentShape(report), report);
        PointFirstSelected(root, emblem, writer, report);
        return true;
    }

    // The diamond border drawn for passive icons: the filled one sits behind the icon, the outline-only
    // one is used for the glow and the selection outline.
    private SkillNodeShape LoadTalentShape(StringBuilder report)
    {
        Sprite filled = AssetDatabase.LoadAssetAtPath<Sprite>(TalentBorderPath);
        Sprite outline = AssetDatabase.LoadAssetAtPath<Sprite>(TalentOutlinePath);
        if (filled == null || outline == null) report.AppendLine($"WARNING: {TalentBorderPath} or {TalentOutlinePath} is missing: set Talents > TalentLineView > Talent Shape by hand.");
        return new SkillNodeShape(filled, outline, outline);
    }

    private SkillPanelUI FindPanel(GameObject root)
    {
        foreach (SkillPanelUI panel in root.GetComponentsInChildren<SkillPanelUI>(true))
        {
            if (panel.name == SkillPanelName) return panel;
        }
        return null;
    }

    private void PointFirstSelected(GameObject root, GameObject emblem, SerializedFieldWriter writer, StringBuilder report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null)
        {
            report.AppendLine("WARNING: no PlayerUI found: set its Skill First Selected to the Class Emblem by hand.");
            return;
        }
        SerializedObject fields = new SerializedObject(playerUI);
        writer.SetObject(fields, "skillFirstSelected", emblem);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerUI's Skill First Selected at the Class Emblem (for controllers).");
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

    private void Finish(StringBuilder report, bool isDone)
    {
        if (isDone)
        {
            report.AppendLine();
            report.AppendLine("Next: open Prefab_Player and check the Skill Panel, then test in Play Mode.");
            report.AppendLine("Fill in the Warrior, Magician, Archer and Rogue ClassDefinitions as their skills are made.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(isDone ? "Skill panel migrated" : "Skill panel migration stopped", lastReport, "OK");
    }
}
