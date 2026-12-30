using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time migration to the new Quest Info and Dialogue panels. Rebuilds both inside the player
/// prefab, wires QuestInfoPanel, DialoguePanelUI and PlayerInteract, and points PlayerUI's first
/// selected buttons at the new ones. Commit first; delete this folder once the panels are checked.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Quest And Dialogue Migration")]
public class QuestDialogueMigration : ScriptableObject
{
    private const string DefaultPlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string DialoguePanelName = "Dialogue Panel";

    [SerializeField] private GameObject playerPrefab;
    [SerializeField, TextArea(3, 20)] private string lastReport;

    public void Run()
    {
        StringBuilder report = new StringBuilder();
        if (!TryLoadTheme(out UIThemeSettings settings, out UITheme theme, report) || !TryFindPrefab(out string path, report))
        {
            Finish(report, false);
            return;
        }

        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements kit = new UIKitElements(settings, theme, writer);
        string missingKit = kit.FindMissingKitPrefab(UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName,
            UIKitPrefabFactory.TextTitleName, UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.PanelInsetName, UIKitPrefabFactory.SlotName);
        if (missingKit != null)
        {
            report.AppendLine($"FAILED: the kit prefab '{missingKit}' is missing from {UIKitElements.KitFolder}.");
            Finish(report, false);
            return;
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
            Finish(report, isDone);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Migrate(GameObject root, UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, StringBuilder report)
    {
        QuestInfoPanel questPanel = root.GetComponentInChildren<QuestInfoPanel>(true);
        RectTransform dialoguePanel = FindDialoguePanel(root);
        if (questPanel == null || dialoguePanel == null)
        {
            report.AppendLine($"FAILED: couldn't find {(questPanel == null ? "the QuestInfoPanel" : $"'{DialoguePanelName}'")} in {root.name}.");
            return false;
        }
        bool isQuestBuilt = questPanel.transform.Find(MigratedPanelShell.WindowObjectName) != null;
        bool isDialogueBuilt = dialoguePanel.Find(MigratedPanelShell.WindowObjectName) != null;
        if (isQuestBuilt != isDialogueBuilt)
        {
            report.AppendLine("Stopped: only one of the two panels has its new Window. Revert the prefab to the last commit and run again.");
            return false;
        }
        // Running again rebuilds both windows in place, for layout changes; Legacy UI is left alone.
        report.AppendLine(isQuestBuilt ? "Rebuilding both panels' windows (already migrated)." : "First run: migrating both panels.");

        UIPolishFactory polish = new UIPolishFactory(settings, theme, writer);
        MigratedPanelShell shell = new MigratedPanelShell(settings, theme, writer, kit, polish);
        GameObject accept = new QuestInfoPanelBuilder(settings, theme, writer, kit, polish, shell).Build(questPanel, report);
        DialoguePanelUI dialogue = new DialoguePanelBuilder(writer, kit, polish, shell).Build(dialoguePanel, report);

        WirePlayerInteract(root, dialogue, writer, report);
        PointFirstSelected(root, accept, dialogue, writer, report);
        return true;
    }

    private RectTransform FindDialoguePanel(GameObject root)
    {
        foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == DialoguePanelName) return rect;
        }
        return null;
    }

    private void WirePlayerInteract(GameObject root, DialoguePanelUI dialogue, SerializedFieldWriter writer, StringBuilder report)
    {
        PlayerInteract interact = root.GetComponentInChildren<PlayerInteract>(true);
        if (interact == null)
        {
            report.AppendLine("WARNING: no PlayerInteract found: set its Dialogue Panel UI by hand.");
            return;
        }
        SerializedObject fields = new SerializedObject(interact);
        writer.SetObject(fields, "dialoguePanelUI", dialogue);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerInteract at the new DialoguePanelUI.");
    }

    private void PointFirstSelected(GameObject root, GameObject accept, DialoguePanelUI dialogue, SerializedFieldWriter writer, StringBuilder report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        GameObject continueButton = null;
        foreach (UnityEngine.UI.Button button in dialogue.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (button.name == "Continue Button") continueButton = button.gameObject;
        }
        if (playerUI == null)
        {
            report.AppendLine("WARNING: no PlayerUI found: set Quest Info and Interact First Selected by hand.");
            return;
        }
        SerializedObject fields = new SerializedObject(playerUI);
        writer.SetObject(fields, "questInfoFirstSelected", accept);
        writer.SetObject(fields, "interactfirstSelected", continueButton);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerUI's first selected buttons at Accept and Continue (for controllers).");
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
            report.AppendLine("Next: open Prefab_Player and check both panels, then talk to a quest NPC and a plain NPC in Play Mode.");
            report.AppendLine("NPC portraits are filmed live. To tweak the zoom, change Camera Height / Orthographic Size on each portrait's Live View.");
            report.AppendLine("Optional: give NPCs a Combat Class on their NPCData, or a hand-drawn Portrait sprite.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(isDone ? "Quest and Dialogue panels migrated" : "Quest and Dialogue migration stopped", lastReport, "OK");
    }
}
