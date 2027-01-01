using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME TOOL PART. Runs the tracker setup and returns what it did, line by line: the settings,
/// the fade and right alignment on the desktop tracker, the left alignment kept on the mobile
/// variant, then the settings binder on the player. Prefabs are opened with LoadPrefabContents,
/// changed, saved and closed, so no scene is touched.
/// </summary>
public class TrackerFadeRunner
{
    private const string DesktopPath = "Assets/Prefabs/UI/Tracker/Prefab_UI_Tracker.prefab";
    private const string MobilePath = "Assets/Prefabs/UI/Tracker/Prefab_UI_Tracker_Mobile.prefab";
    private const string PlayerPath = "Assets/Prefabs/Prefab_Player.prefab";

    private readonly List<string> report = new List<string>();
    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();

    public IReadOnlyList<string> Report => report;

    public void Run(TrackerFadeTool tool)
    {
        if (!Exists(DesktopPath) || !Exists(MobilePath) || !Exists(PlayerPath)) return;
        TrackerFadeSettingsFactory settings = new TrackerFadeSettingsFactory(writer, report);
        if (!settings.Build(tool.DefaultDelaySeconds)) return;

        TrackerFadeWiring wiring = new TrackerFadeWiring(writer, report);
        TrackerLayoutMirror mirror = new TrackerLayoutMirror(report);
        // Read before the desktop changes: afterwards the variant would already inherit the mirrored values.
        List<Vector2> mobileLayout = ReadPrefab(MobilePath, mirror.Read);
        bool isFirstRun = false;
        EditPrefab(DesktopPath, root =>
        {
            isFirstRun = wiring.AddFade(root);
            if (isFirstRun) mirror.AlignRight(root);
        });
        if (isFirstRun)
        {
            AssetDatabase.ImportAsset(MobilePath, ImportAssetOptions.ForceUpdate);
            EditPrefab(MobilePath, root => mirror.Restore(root, mobileLayout));
        }
        AssetDatabase.ImportAsset(PlayerPath, ImportAssetOptions.ForceUpdate);
        EditPrefab(PlayerPath, root => wiring.AddSettingsBinder(root, settings));
    }

    private bool Exists(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return true;
        report.Add("FAILED: " + path + " wasn't found.");
        return false;
    }

    private List<Vector2> ReadPrefab(string path, System.Func<GameObject, List<Vector2>> read)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            return read(root);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void EditPrefab(string path, System.Action<GameObject> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) report.Add("FAILED to save " + path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
