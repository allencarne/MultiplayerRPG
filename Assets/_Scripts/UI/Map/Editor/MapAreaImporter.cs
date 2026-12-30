using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Turns the old map's area names (the texts under Canvas_WorldSpace) into Area map markers under a
/// "Map Areas" object, keeping their names and places. Names that already have a marker are skipped,
/// so it's safe to press twice. Undo removes what it made.
/// </summary>
public class MapAreaImporter
{
    private const string OldCanvasName = "Canvas_WorldSpace";
    private const string HolderName = "Map Areas";

    public void Import(Scene scene, StringBuilder report)
    {
        List<TMP_Text> labels = FindOldLabels(scene);
        if (labels.Count == 0)
        {
            report.AppendLine($"No old area names found: '{scene.name}' has no texts under {OldCanvasName}.");
            return;
        }

        HashSet<string> existing = GetExistingAreaNames(scene);
        Transform holder = null;
        int created = 0;
        foreach (TMP_Text label in labels)
        {
            string areaName = Clean(label.text);
            if (string.IsNullOrEmpty(areaName) || !existing.Add(areaName)) continue;
            if (holder == null) holder = GetOrCreateHolder(scene);
            CreateMarker(holder, areaName, label.transform.position);
            created++;
        }
        if (created > 0) EditorSceneManager.MarkSceneDirty(scene);
        report.AppendLine(created > 0
            ? $"Made {created} Area markers under '{HolderName}' from the old map names. Save the scene, then Bake Map."
            : "Every old area name already has an Area marker; nothing new was made.");
    }

    private List<TMP_Text> FindOldLabels(Scene scene)
    {
        List<TMP_Text> labels = new List<TMP_Text>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.name == OldCanvasName) labels.AddRange(canvas.GetComponentsInChildren<TMP_Text>(true));
            }
        }
        return labels;
    }

    private HashSet<string> GetExistingAreaNames(Scene scene)
    {
        HashSet<string> names = new HashSet<string>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MapMarker marker in root.GetComponentsInChildren<MapMarker>(true))
            {
                if (marker.Kind == MapMarkerKind.Area) names.Add(marker.DisplayName);
            }
        }
        return names;
    }

    private Transform GetOrCreateHolder(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == HolderName) return root.transform;
        }
        GameObject holder = new GameObject(HolderName);
        SceneManager.MoveGameObjectToScene(holder, scene);
        Undo.RegisterCreatedObjectUndo(holder, "Import map area names");
        return holder.transform;
    }

    private void CreateMarker(Transform holder, string areaName, Vector3 position)
    {
        GameObject area = new GameObject(areaName);
        Undo.RegisterCreatedObjectUndo(area, "Import map area names");
        area.transform.SetParent(holder, false);
        area.transform.position = new Vector3(position.x, position.y, 0f);
        area.AddComponent<MapMarker>().Configure(MapMarkerKind.Area, areaName);
    }

    // The old labels may hold rich-text tags and line breaks, which a map label doesn't want.
    private string Clean(string text) => Regex.Replace(text ?? "", "<.*?>", "").Replace('\n', ' ').Trim();
}
