using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME tool: adds the new tooltip to Prefab_Player. It puts a "Tooltip Layer" at the top of the
/// PlayerUI canvas, holding a TooltipPresenter and a Prefab_UI_Kit_Tooltip instance.
/// Create one with Create > Scriptable Objects > UI > Migration > Tooltip Layer Setup, press the button,
/// check it in Play Mode, then delete this Editor folder and the asset.
/// </summary>
/// <remarks>
/// Changes nothing else: the old ToolTip object and every script that uses it keep working until the
/// callers are moved over. Running it again does nothing once the layer exists.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Migration/Tooltip Layer Setup")]
public class TooltipLayerSetup : ScriptableObject
{
    private const string DialogTitle = "Tooltip Layer Setup";
    private const string CanvasName = "PlayerUI";
    private const string LayerName = "Tooltip Layer";
    private const string TooltipObjectName = "Tooltip";
    // Above every panel on the HUD; nothing else in the player UI overrides sorting.
    private const int SortingOrder = 100;

    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject tooltipPrefab;

    // Called by Unity when the asset is created.
    private void Reset()
    {
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
        tooltipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIKitElements.KitFolder + "/" + UIKitPrefabFactory.TooltipName + ".prefab");
    }

    public void Run()
    {
        List<string> report = new List<string>();
        if (CanRun(report)) PlaceInPrefab(report);
        EditorUtility.DisplayDialog(DialogTitle, string.Join("\n", report), "OK");
    }

    private bool CanRun(List<string> report)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) report.Add("Exit Play Mode first.");
        else if (playerPrefab == null) report.Add("Assign the Player Prefab.");
        else if (tooltipPrefab == null || tooltipPrefab.GetComponent<TooltipView>() == null)
        {
            report.Add($"Assign the Tooltip Prefab ({UIKitPrefabFactory.TooltipName}). Build the UI kit first if it's missing.");
        }
        return report.Count == 0;
    }

    private void PlaceInPrefab(List<string> report)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!TryPlace(root, report)) return;
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Saved {playerPrefab.name}." : $"FAILED to save {playerPrefab.name}. Nothing was changed.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool TryPlace(GameObject root, List<string> report)
    {
        Canvas canvas = FindCanvas(root);
        if (canvas == null)
        {
            report.Add($"No '{CanvasName}' canvas in {playerPrefab.name}. Nothing was changed.");
            return false;
        }
        if (canvas.transform.Find(LayerName) != null)
        {
            report.Add($"'{CanvasName}/{LayerName}' already exists. Nothing was changed.");
            return false;
        }

        GameObject layer = CreateLayer(canvas);
        GameObject tooltip = (GameObject)PrefabUtility.InstantiatePrefab(tooltipPrefab, layer.transform);
        tooltip.name = TooltipObjectName;
        tooltip.SetActive(false); // The presenter turns it on when there's something to show.
        WirePresenter(layer.GetComponent<TooltipPresenter>(), tooltip);

        report.Add($"Added '{CanvasName}/{LayerName}' as its last child, with a TooltipPresenter.");
        report.Add($"Added a {tooltipPrefab.name} instance under it, named '{TooltipObjectName}' (turned off).");
        report.Add($"The layer is a nested Canvas with Override Sorting, order {SortingOrder}, on PlayerUI's sorting layer.");
        report.Add("The old ToolTip object and its scripts are untouched.");
        return true;
    }

    private Canvas FindCanvas(GameObject root)
    {
        foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
        {
            if (canvas.name == CanvasName) return canvas;
        }
        return null;
    }

    // Fills the whole canvas, so the tooltip can go anywhere on screen. No GraphicRaycaster: it never takes clicks.
    private GameObject CreateLayer(Canvas parentCanvas)
    {
        GameObject layer = new GameObject(LayerName, typeof(RectTransform));
        layer.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)layer.transform;
        rect.SetParent(parentCanvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.SetAsLastSibling();

        Canvas canvas = layer.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = parentCanvas.sortingLayerID;
        canvas.sortingOrder = SortingOrder;
        canvas.additionalShaderChannels = parentCanvas.additionalShaderChannels; // TextMesh Pro needs these.

        layer.AddComponent<TooltipPresenter>();
        return layer;
    }

    private void WirePresenter(TooltipPresenter presenter, GameObject tooltip)
    {
        SerializedFieldWriter writer = new SerializedFieldWriter();
        SerializedObject fields = new SerializedObject(presenter);
        writer.SetObject(fields, "view", tooltip.GetComponent<TooltipView>());
        writer.SetObject(fields, "appear", tooltip.GetComponent<UIAppear>());
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
