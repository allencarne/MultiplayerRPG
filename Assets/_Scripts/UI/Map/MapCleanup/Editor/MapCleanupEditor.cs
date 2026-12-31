using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>The Map Cleanup's Inspector: fills in what to clean, previews it, and cleans after a confirmation.</summary>
[CustomEditor(typeof(MapCleanup))]
public class MapCleanupEditor : Editor
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private readonly string[] iconPrefabPaths =
    {
        "Assets/Prefabs/Characters/Enemies/Prefab_Enemy.prefab",
        "Assets/Prefabs/Characters/NPCs/NPC.prefab",
        "Assets/Prefabs/Items/Prefab_Item.prefab",
        "Assets/Prefabs/World Objects/Prefab_Env_Totem.prefab",
        "Assets/Prefabs/World Objects/Prefab_Enc_Beach_Chest.prefab",
        "Assets/Prefabs/World Objects/Prefab_Env_Statue_Pray.prefab",
    };
    private readonly string[] defaultAssets =
    {
        "Assets/_Scripts/UI/PlayerUI/MiniMap.cs",
        "Assets/_Scripts/UI/PlayerUI/WorldMap.cs",
        "Assets/_Scripts/UI/PlayerUI/WorldMapLog.cs",
        "Assets/_Scripts/UI/Map/Editor/MapAreaImporter.cs",
        "Assets/Settings/MiniMap.renderTexture",
        "Assets/Settings/WorldMap.renderTexture",
        "Assets/Art/UI/Map/Spr_UI_Map_Chest.png",
        "Assets/Art/UI/Map/Spr_UI_Map_Chest_Open.png",
        "Assets/Art/UI/Map/Spr_UI_Map_Event.png",
        "Assets/Art/UI/Map/Spr_UI_Map_Player_Ring.png",
        "Assets/Art/UI/Map/Spr_UI_Map_Statue.png",
        "Assets/Art/UI/Map/Spr_UI_Map_Statue_Done.png",
        "Assets/Art/UI/Map/Spr_UI_Map_Vendor.png",
        "Assets/Art/UI/MiniIcon/Spr_MiniIcon_Cross.png",
        "Assets/ScriptableObjects/World Map Setup.asset",
        "Assets/ScriptableObjects/Minimap Setup.asset",
        "Assets/ScriptableObjects/New Journal Tracker Setup.asset",
        "Assets/_Scripts/UI/Map/WorldMapSetup",
        "Assets/_Scripts/UI/Map/MinimapSetup",
    };

    private string lastReport;

    private void OnEnable()
    {
        MapCleanup setup = (MapCleanup)target;
        List<GameObject> iconPrefabs = new List<GameObject>();
        foreach (string path in iconPrefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) iconPrefabs.Add(prefab);
        }
        setup.FillBlanks(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath), iconPrefabs.ToArray(), defaultAssets);
        EditorUtility.SetDirty(setup);
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        MapCleanup setup = (MapCleanup)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Removes the old camera minimap's leftovers and the map setup tools. Commit first, and open the Beach scene. " +
            "Press Preview to see the list, then Clean Up. Objects still in use are kept and listed. Assets go to the " +
            "Recycle Bin. Afterwards save the scene, then delete this asset and the MapCleanup folder.", MessageType.Info);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Preview", GUILayout.Height(28f))) EditorApplication.delayCall += () => Run(setup, true);
        if (GUILayout.Button("Clean Up", GUILayout.Height(28f))) EditorApplication.delayCall += () => Confirm(setup);
        EditorGUILayout.EndHorizontal();
        if (!string.IsNullOrEmpty(lastReport)) EditorGUILayout.HelpBox(lastReport, MessageType.None);
    }

    private void Confirm(MapCleanup setup)
    {
        List<string> preview = new List<string>();
        new MapCleaner(preview).Clean(setup, true);
        string message = string.Join("\n\n", preview) + "\n\nGo ahead?";
        if (EditorUtility.DisplayDialog("Clean up the old map?", message, "Clean Up", "Cancel")) Run(setup, false);
    }

    private void Run(MapCleanup setup, bool dryRun)
    {
        List<string> report = new List<string>();
        bool isDone = new MapCleaner(report).Clean(setup, dryRun);
        if (!dryRun) AssetDatabase.SaveAssets();
        lastReport = string.Join("\n\n", report);
        Debug.Log($"{setup.name}: {(dryRun ? "Preview" : isDone ? "Clean-up finished" : "Clean-up stopped")}.\n{lastReport}", setup);
        if (!dryRun) EditorUtility.DisplayDialog(isDone ? "Old map cleaned up" : "Clean-up stopped", lastReport, "OK");
        Repaint();
    }
}
