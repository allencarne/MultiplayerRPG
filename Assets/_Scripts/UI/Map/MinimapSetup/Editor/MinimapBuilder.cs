using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time: replaces both HUD minimaps in the Player prefab with the new baked-map minimaps, and
/// switches off everything the old camera minimap needed. Nothing is deleted: old objects are turned
/// off (old minimaps go into each HUD's "Legacy UI" object) so they can be checked, then removed by hand.
/// </summary>
public class MinimapBuilder
{
    // By name, so this tool still compiles once the old scripts are deleted.
    private const string OldMinimapScript = "MiniMap";
    private const string LegacyName = "Legacy UI (old, disabled)";
    private const string DisabledSuffix = " (old, disabled)";
    private const string RingSpritePath = "Assets/Art/UI/Map/Spr_UI_Map_Player_Ring.png";
    private readonly string[] oldPlayerChildren = { "Map Camera", "MapIcon" };
    private const string OldWorldCanvas = "Canvas_WorldSpace";
    private const string OldIconChild = "MapIcon";

    private readonly UIThemeSettings settings;
    private readonly List<string> report;

    public MinimapBuilder(UIThemeSettings settings, List<string> report)
    {
        this.settings = settings;
        this.report = report;
    }

    public bool Build(GameObject playerPrefab, MapIconSet icons, GameObject[] markedPrefabs)
    {
        SerializedFieldWriter writer = new SerializedFieldWriter();
        UITheme theme = settings.CurrentTheme;
        UIKitElements kit = new UIKitElements(settings, theme, writer);
        MinimapLayout layout = new MinimapLayout(settings, kit, new UIPolishFactory(settings, theme, writer), writer);
        string missing = kit.FindMissingKitPrefab(layout.KitPrefabs);
        if (missing != null) return Fail($"the kit prefab {missing} is missing from {UIKitElements.KitFolder}.");
        if (icons == null) return Fail("set the Map Icon Set (SO_MapIcons) on the setup asset.");

        MinimapLinks links = new MinimapLinks { Icons = icons, Ring = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath) };
        if (!BuildIntoPlayer(playerPrefab, layout, links)) return false;
        foreach (GameObject prefab in markedPrefabs) if (prefab != null) TurnOffOldIcon(prefab);
        TurnOffOldWorldCanvas();
        return true;
    }

    private bool BuildIntoPlayer(GameObject playerPrefab, MinimapLayout layout, MinimapLinks links)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            links.PlayerUI = root.GetComponentInChildren<PlayerUI>(true);
            if (links.PlayerUI == null) return Fail("the Player prefab has no PlayerUI.");
            if (links.PlayerUI.GetComponentInChildren<MinimapPanel>(true) != null) return Fail("the Player prefab already has a new Minimap. Delete it first to build again.");
            links.Player = root.transform;

            List<RectTransform> oldMinimaps = FindOldMinimaps(links.PlayerUI.transform);
            if (oldMinimaps.Count == 0) return Fail("found no old MiniMap in the Player prefab.");
            GameObject mobileHud = new SerializedObject(links.PlayerUI).FindProperty("MobileHUD").objectReferenceValue as GameObject;

            MapTooltip pcTooltip = null;
            foreach (RectTransform old in oldMinimaps)
            {
                bool isMobile = mobileHud != null && old.IsChildOf(mobileHud.transform);
                if (!isMobile && pcTooltip == null) pcTooltip = layout.BuildTooltip(old.parent);
                layout.Build(old, links, isMobile ? null : pcTooltip);
                MoveToLegacy(old);
                report.Add($"Built a new {(isMobile ? "mobile" : "PC")} minimap where '{old.parent.parent.name}/{old.name}' was.");
            }
            foreach (string childName in oldPlayerChildren) TurnOff(root.transform.Find(childName), $"the player's '{childName}'");

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) return Fail($"couldn't save {path}.");
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private List<RectTransform> FindOldMinimaps(Transform playerUI)
    {
        List<RectTransform> found = new List<RectTransform>();
        foreach (MonoBehaviour behaviour in playerUI.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null || behaviour.GetType().Name != OldMinimapScript) continue;
            if (behaviour.transform.parent != null && behaviour.transform.parent.name == LegacyName) continue;
            found.Add((RectTransform)behaviour.transform);
        }
        return found;
    }

    private void MoveToLegacy(RectTransform old)
    {
        Transform parent = old.parent;
        Transform legacy = parent.Find(LegacyName);
        if (legacy == null)
        {
            GameObject created = new GameObject(LegacyName, typeof(RectTransform));
            created.layer = LayerMask.NameToLayer("UI");
            created.transform.SetParent(parent, false);
            created.SetActive(false);
            legacy = created.transform;
        }
        old.SetParent(legacy, false);
    }

    private void TurnOff(Transform target, string description)
    {
        if (target == null) return;
        target.gameObject.SetActive(false);
        if (!target.name.EndsWith(DisabledSuffix)) target.name += DisabledSuffix;
        report.Add($"Turned off {description}.");
    }

    // The old minimap's icon sprites on statues and chests; the scripts no longer use them.
    private void TurnOffOldIcon(GameObject prefab)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform icon = FindChild(root.transform, OldIconChild);
            if (icon == null)
            {
                report.Add($"No '{OldIconChild}' in {prefab.name}; nothing to turn off.");
                return;
            }
            TurnOff(icon, $"'{OldIconChild}' in {prefab.name}");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child != parent && child.name == childName) return child;
        }
        return null;
    }

    // The old area names in the world; the map's Area markers replaced them.
    private void TurnOffOldWorldCanvas()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            {
                if (sceneRoot.name != OldWorldCanvas || !sceneRoot.activeSelf) continue;
                Undo.RecordObject(sceneRoot, "Turn off old map labels");
                sceneRoot.SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene);
                report.Add($"Turned off '{OldWorldCanvas}' in {scene.name}. SAVE THE SCENE.");
            }
        }
    }

    private bool Fail(string reason)
    {
        report.Add("FAILED: " + reason);
        return false;
    }
}
