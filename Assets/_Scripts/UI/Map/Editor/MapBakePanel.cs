using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The bake controls shown on both MapDefinition and SceneMap: whether the map is up to date, a Bake
/// button, a check for changes, the old-area-name import and a small preview of the picture.
/// </summary>
/// <remarks>The status scans every tile, so it's worked out when the Inspector opens or on request, not every repaint.</remarks>
public class MapBakePanel
{
    private const float PreviewHeight = 120f;

    private readonly MapBaker baker = new MapBaker();
    private readonly MapAreaImporter importer = new MapAreaImporter();
    private MapDefinition checkedDefinition;
    private MapBakeStatus status;
    private string lastReport;

    public void Draw(MapDefinition definition, Editor owner)
    {
        if (definition == null) return;
        if (checkedDefinition != definition) Refresh(definition);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Map picture", EditorStyles.boldLabel);
        DrawStatus(definition);
        DrawButtons(definition, owner);
        if (!string.IsNullOrEmpty(lastReport)) EditorGUILayout.HelpBox(lastReport, MessageType.None);
        DrawPreview(definition);
    }

    public void Refresh(MapDefinition definition)
    {
        checkedDefinition = definition;
        status = baker.GetStatus(definition);
    }

    private void DrawStatus(MapDefinition definition)
    {
        switch (status)
        {
            case MapBakeStatus.NoSceneName:
                EditorGUILayout.HelpBox("Set Scene Name to the scene this map is baked from.", MessageType.Warning);
                break;
            case MapBakeStatus.SceneNotOpen:
                EditorGUILayout.HelpBox($"Open the '{definition.SceneName}' scene to bake or check this map.", MessageType.Info);
                break;
            case MapBakeStatus.NotBaked:
                EditorGUILayout.HelpBox("Not baked yet. Press Bake Map.", MessageType.Warning);
                break;
            case MapBakeStatus.OutOfDate:
                EditorGUILayout.HelpBox($"Out of date: the scene's tiles or map sprites changed since the last bake ({definition.BakedOn}). Press Bake Map.", MessageType.Warning);
                break;
            default:
                EditorGUILayout.HelpBox($"Up to date (baked {definition.BakedOn}).", MessageType.Info);
                break;
        }
    }

    // delayCall runs the work after the Inspector finishes drawing; rendering mid-draw causes layout errors.
    private void DrawButtons(MapDefinition definition, Editor owner)
    {
        bool canBake = status != MapBakeStatus.NoSceneName && status != MapBakeStatus.SceneNotOpen;
        using (new EditorGUI.DisabledScope(!canBake))
        {
            if (GUILayout.Button("Bake Map", GUILayout.Height(28f))) EditorApplication.delayCall += () => Bake(definition, owner);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Check for changes")) Refresh(definition);
            if (GUILayout.Button("Import old area names")) EditorApplication.delayCall += () => ImportAreas(definition, owner);
            EditorGUILayout.EndHorizontal();
        }
    }

    private void Bake(MapDefinition definition, Editor owner)
    {
        StringBuilder report = new StringBuilder();
        bool isBaked = baker.Bake(definition, report);
        Finish(definition, owner, report, isBaked);
    }

    private void ImportAreas(MapDefinition definition, Editor owner)
    {
        StringBuilder report = new StringBuilder();
        importer.Import(SceneManager.GetSceneByName(definition.SceneName), report);
        Finish(definition, owner, report, true);
    }

    private void Finish(MapDefinition definition, Editor owner, StringBuilder report, bool isSuccess)
    {
        lastReport = report.ToString().TrimEnd();
        if (isSuccess) Debug.Log($"{definition.name}: {lastReport}", definition);
        else Debug.LogError($"{definition.name}: {lastReport}", definition);
        Refresh(definition);
        owner.Repaint();
    }

    private void DrawPreview(MapDefinition definition)
    {
        Texture2D picture = definition.MapTexture;
        if (picture == null) return;
        float width = Mathf.Min(EditorGUIUtility.currentViewWidth - 40f, PreviewHeight * picture.width / picture.height);
        Rect area = GUILayoutUtility.GetRect(width, width * picture.height / picture.width, GUILayout.ExpandWidth(false));
        EditorGUI.DrawPreviewTexture(area, picture, null, ScaleMode.ScaleToFit);
        EditorGUILayout.LabelField($"{picture.width}x{picture.height} px, {definition.Markers.Count} markers", EditorStyles.miniLabel);
    }
}
