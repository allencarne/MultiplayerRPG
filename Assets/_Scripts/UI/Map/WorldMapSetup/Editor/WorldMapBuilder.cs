using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time: builds the new world map into the Player prefab, points PlayerUI at it, and moves the
/// old Map Panel into the disabled "Legacy UI" object, untouched, until it's deleted by hand.
/// </summary>
public class WorldMapBuilder
{
    private const string PanelName = "World Map";
    private const string LegacyName = "Legacy UI (old, disabled)";

    private readonly UIThemeSettings settings;
    private readonly List<string> report;

    public WorldMapBuilder(UIThemeSettings settings, List<string> report)
    {
        this.settings = settings;
        this.report = report;
    }

    public bool Build(GameObject playerPrefab, QuestList questList)
    {
        SerializedFieldWriter writer = new SerializedFieldWriter();
        UITheme theme = settings.CurrentTheme;
        UIKitElements kit = new UIKitElements(settings, theme, writer);
        WorldMapLayout layout = new WorldMapLayout(settings, kit, new UIPolishFactory(settings, theme, writer), writer);
        string missing = kit.FindMissingKitPrefab(layout.KitPrefabs);
        if (missing != null) return Fail($"the kit prefab {missing} is missing from {UIKitElements.KitFolder}. Build the UI kit first.");

        MapIconFactory icons = new MapIconFactory();
        WorldMapLinks links = new WorldMapLinks { QuestList = questList, Icons = icons.LoadOrCreateIconSet(report) };
        links.Ring = icons.Ring;
        links.QuestIcon = icons.QuestIcon;

        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!FindLinks(root, links)) return false;
            Transform parent = links.PlayerUI.transform;
            if (parent.Find(PanelName) != null) return Fail($"the Player prefab already has a '{PanelName}'. Delete it first to build again.");

            SerializedObject playerUIFields = new SerializedObject(links.PlayerUI);
            GameObject oldPanel = playerUIFields.FindProperty("mapPanel").objectReferenceValue as GameObject;
            int index = oldPanel != null && oldPanel.transform.parent == parent ? oldPanel.transform.GetSiblingIndex() : parent.childCount;

            layout.Build(parent, index, links);
            writer.SetObject(playerUIFields, "mapPanel", layout.Root);
            writer.SetObject(playerUIFields, "mapFirstSelected", layout.FirstSelected);
            playerUIFields.ApplyModifiedPropertiesWithoutUndo();
            layout.Root.SetActive(false);
            if (oldPanel != null) MoveToLegacy(oldPanel, parent);

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) return Fail($"couldn't save {path}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        report.Add($"Built '{PanelName}' into {path} and pointed PlayerUI's Map Panel and Map First Selected at it.");
        return true;
    }

    private bool FindLinks(GameObject root, WorldMapLinks links)
    {
        links.PlayerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (links.PlayerUI == null) return Fail("the prefab has no PlayerUI.");
        links.Player = root.transform;
        links.PlayerQuest = root.GetComponentInChildren<PlayerQuest>(true);
        if (links.PlayerQuest == null) report.Add("NOTE: no PlayerQuest found, so the card won't count quests until one is assigned.");
        if (links.QuestList == null) report.Add("NOTE: no Quest List set on the setup asset, so the card won't count quests until one is assigned.");
        return true;
    }

    private void MoveToLegacy(GameObject oldPanel, Transform parent)
    {
        Transform legacy = parent.Find(LegacyName);
        if (legacy == null)
        {
            GameObject created = new GameObject(LegacyName, typeof(RectTransform));
            created.layer = LayerMask.NameToLayer("UI");
            created.transform.SetParent(parent, false);
            created.SetActive(false);
            legacy = created.transform;
        }
        oldPanel.transform.SetParent(legacy, false);
        report.Add($"Moved the old '{oldPanel.name}' into '{LegacyName}'. Delete it once the new map works.");
    }

    private bool Fail(string reason)
    {
        report.Add("FAILED: " + reason);
        return false;
    }
}
