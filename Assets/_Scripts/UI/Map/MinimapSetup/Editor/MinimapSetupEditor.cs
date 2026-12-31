using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>The Minimap Setup's Inspector: fills in the usual assets and offers the Build button.</summary>
[CustomEditor(typeof(MinimapSetup))]
public class MinimapSetupEditor : Editor
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string IconSetPath = "Assets/ScriptableObjects/Maps/SO_MapIcons.asset";
    private const string TotemSpawnerPath = "Assets/Prefabs/Spawner/Prefab_Spawner_Totem.prefab";
    private readonly string[] markedPrefabPaths =
    {
        "Assets/Prefabs/World Objects/Prefab_Env_Statue_Pray.prefab",
        "Assets/Prefabs/World Objects/Prefab_Enc_Beach_Chest.prefab",
    };

    private void OnEnable()
    {
        MinimapSetup setup = (MinimapSetup)target;
        List<GameObject> marked = new List<GameObject>();
        foreach (string path in markedPrefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) marked.Add(prefab);
        }
        setup.FillBlanks(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath), FindOnly<UIThemeSettings>(),
            AssetDatabase.LoadAssetAtPath<MapIconSet>(IconSetPath), marked.ToArray());
        setup.FillTotemSpawner(AssetDatabase.LoadAssetAtPath<GameObject>(TotemSpawnerPath));
        EditorUtility.SetDirty(setup);
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        MinimapSetup setup = (MinimapSetup)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Replaces both HUD minimaps in the Player prefab with the new ones, in the same spots, and turns off the " +
            "old camera minimap's parts: the Map Camera, the player's MapIcon, the MapIcon on the prefabs listed, and " +
            "Canvas_WorldSpace in any open scene. Commit first, and open the Beach scene. Afterwards: check both minimaps " +
            "in Play Mode, then delete this asset and the MinimapSetup folder.", MessageType.Info);
        using (new EditorGUI.DisabledScope(setup.PlayerPrefab == null || setup.ThemeSettings == null || setup.IconSet == null))
        {
            if (GUILayout.Button("Build Minimaps", GUILayout.Height(28f))) EditorApplication.delayCall += () => Build(setup);
        }

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Step 2, after Build Minimaps: adds each minimap's side bar (Me, +, -, Map), a pulsing marker for events on " +
            "every map, and the event list to the totem spawner prefab. Commit first. Safe to press again: it skips what's done.",
            MessageType.Info);
        using (new EditorGUI.DisabledScope(setup.PlayerPrefab == null || setup.ThemeSettings == null))
        {
            if (GUILayout.Button("Add Map Extras", GUILayout.Height(28f))) EditorApplication.delayCall += () => AddExtras(setup);
        }

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Step 3, after Add Map Extras: paints smooth icons, makes the player a plain blue dot (no pulsing ring), adds " +
            "green dots for other players, gives running events a smooth orange ring, and moves the minimap's buttons " +
            "into a dark strip inside its frame. Commit first. Safe to press again.", MessageType.Info);
        using (new EditorGUI.DisabledScope(setup.PlayerPrefab == null || setup.IconSet == null))
        {
            if (GUILayout.Button("Update Map Look", GUILayout.Height(28f))) EditorApplication.delayCall += () => UpdateLook(setup);
        }
    }

    private void UpdateLook(MinimapSetup setup)
    {
        List<string> report = new List<string>();
        bool isDone = new MapLookUpdater(report).Update(setup.PlayerPrefab, setup.IconSet);
        AssetDatabase.SaveAssets();
        string text = string.Join("\n\n", report);
        Debug.Log($"{setup.name}: Map look {(isDone ? "updated" : "not updated")}.\n{text}", setup);
        EditorUtility.DisplayDialog(isDone ? "Map look updated" : "Map look not updated", text, "OK");
    }

    private void AddExtras(MinimapSetup setup)
    {
        List<string> report = new List<string>();
        bool isBuilt = new MapExtrasBuilder(setup.ThemeSettings, report).Build(setup.PlayerPrefab, setup.TotemSpawnerPrefab);
        AssetDatabase.SaveAssets();
        if (isBuilt) report.Add("Now select the scene's SceneMap and press Bake Map, so the map has the NPC vendors too.");
        string text = string.Join("\n\n", report);
        Debug.Log($"{setup.name}: Map extras {(isBuilt ? "added" : "stopped")}.\n{text}", setup);
        EditorUtility.DisplayDialog(isBuilt ? "Map extras added" : "Map extras not added", text, "OK");
    }

    private void Build(MinimapSetup setup)
    {
        List<string> report = new List<string>();
        bool isBuilt = new MinimapBuilder(setup.ThemeSettings, report).Build(setup.PlayerPrefab, setup.IconSet, setup.MarkedPrefabs);
        AssetDatabase.SaveAssets();
        string text = string.Join("\n\n", report);
        Debug.Log($"{setup.name}: Minimap setup {(isBuilt ? "finished" : "stopped")}.\n{text}", setup);
        EditorUtility.DisplayDialog(isBuilt ? "Minimaps built" : "Minimaps not built", text, "OK");
    }

    private T FindOnly<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length == 1 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }
}
