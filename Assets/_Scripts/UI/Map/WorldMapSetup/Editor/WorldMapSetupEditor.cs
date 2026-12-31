using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>The World Map Setup's Inspector: fills in the usual assets and offers the Build button.</summary>
[CustomEditor(typeof(WorldMapSetup))]
public class WorldMapSetupEditor : Editor
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";

    private void OnEnable()
    {
        WorldMapSetup setup = (WorldMapSetup)target;
        if (setup.PlayerPrefab != null && setup.ThemeSettings != null && setup.QuestList != null) return;
        setup.FillBlanks(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath), FindOnly<UIThemeSettings>(), FindOnly<QuestList>());
        EditorUtility.SetDirty(setup);
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        WorldMapSetup setup = (WorldMapSetup)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Builds the new full-screen World Map into the Player prefab and moves the old Map Panel into a disabled " +
            "\"Legacy UI\" object. Commit first. Afterwards: check it in Play Mode, then delete this asset and the " +
            "WorldMapSetup folder.", MessageType.Info);
        using (new EditorGUI.DisabledScope(setup.PlayerPrefab == null || setup.ThemeSettings == null))
        {
            if (GUILayout.Button("Build World Map", GUILayout.Height(28f))) EditorApplication.delayCall += () => Build(setup);
        }
    }

    private void Build(WorldMapSetup setup)
    {
        List<string> report = new List<string>();
        bool isBuilt = new WorldMapBuilder(setup.ThemeSettings, report).Build(setup.PlayerPrefab, setup.QuestList);
        AssetDatabase.SaveAssets();
        string text = string.Join("\n\n", report);
        Debug.Log($"{setup.name}: World Map setup {(isBuilt ? "finished" : "stopped")}.\n{text}", setup);
        EditorUtility.DisplayDialog(isBuilt ? "World Map built" : "World Map not built", text, "OK");
    }

    private T FindOnly<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length == 1 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }
}
