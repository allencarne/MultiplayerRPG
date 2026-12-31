using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>The Minimap Setup's Inspector: fills in the usual assets and offers the Build button.</summary>
[CustomEditor(typeof(MinimapSetup))]
public class MinimapSetupEditor : Editor
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string IconSetPath = "Assets/ScriptableObjects/Maps/SO_MapIcons.asset";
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
