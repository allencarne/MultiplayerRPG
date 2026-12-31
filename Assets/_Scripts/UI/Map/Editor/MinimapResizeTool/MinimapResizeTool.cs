using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL. Adds a resize grip to the desktop HUD's minimap in Prefab_Player, on the corner
/// that faces the middle of the screen. Running it again changes nothing once the grip is there.
/// </summary>
/// <remarks>
/// Commit first, run it, check the grip in Play Mode, then delete this folder and the tool's asset.
/// The mobile HUD's minimap is left alone: mobile gets size presets with the mobile chat (step 5).
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Migration/Minimap Resize Tool")]
public class MinimapResizeTool : ScriptableObject
{
    private const string DialogTitle = "Minimap Resize Tool";
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string GripName = "Resize Grip";
    private const float GripSize = 10f;
    private const float MarkLength = 7f;
    private const float MarkThickness = 1f;

    [Tooltip("The minimap's prefab size is 162 x 92; it becomes the size double-click goes back to.")]
    [SerializeField] private Vector2 minSize = new Vector2(110f, 64f);
    [SerializeField] private Vector2 maxSize = new Vector2(260f, 180f);
    [SerializeField] private string saveKey = "Minimap";

    private readonly UIResizeRules rules = new UIResizeRules();
    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();
    private string lastReport;

    public string LastReport => lastReport;

    public void Apply()
    {
        List<string> report = new List<string>();
        UIThemeSettings settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (EditorApplication.isPlayingOrWillChangePlaymode) report.Add("Exit Play Mode first.");
        else if (settings == null || settings.DefaultTheme == null) report.Add("No UI theme settings found. Build the UI kit first.");
        else AddGripToPrefab(settings, report);

        lastReport = string.Join("\n", report);
        EditorUtility.DisplayDialog(DialogTitle, lastReport, "OK");
    }

    private void AddGripToPrefab(UIThemeSettings settings, List<string> report)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            MinimapPanel minimap = FindDesktopMinimap(root, report);
            if (minimap == null || !AddGrip(minimap, settings, report)) return;
            bool isSaved = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath) != null;
            report.Add(isSaved ? "Saved " + PlayerPrefabPath : "FAILED to save " + PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // PlayerUI turns its HUD on for desktop and its Mobile HUD on for phones; only the desktop one gets a grip.
    private MinimapPanel FindDesktopMinimap(GameObject root, List<string> report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null)
        {
            report.Add("No PlayerUI in the player prefab, so the desktop HUD can't be found. Nothing changed.");
            return null;
        }
        GameObject hud = new SerializedObject(playerUI).FindProperty("HUD").objectReferenceValue as GameObject;
        if (hud == null)
        {
            report.Add("PlayerUI's HUD field is empty. Nothing changed.");
            return null;
        }
        MinimapPanel[] found = hud.GetComponentsInChildren<MinimapPanel>(true);
        if (found.Length != 1)
        {
            report.Add($"Expected one MinimapPanel under '{hud.name}', found {found.Length}. Nothing changed.");
            return null;
        }
        return found[0];
    }

    private bool AddGrip(MinimapPanel minimap, UIThemeSettings settings, List<string> report)
    {
        if (minimap.GetComponentInChildren<UIResizeHandle>(true) != null)
        {
            report.Add($"'{minimap.name}' already has a resize grip. Nothing changed.");
            return false;
        }

        RectTransform window = (RectTransform)minimap.transform;
        UIResizeCorner corner = CornerFacingScreenCentre(window);
        UIKitElements kit = new UIKitElements(settings, settings.DefaultTheme, writer);
        GameObject grip = CreateGrip(kit, window, corner);
        CanvasGroup mark = CreateMark(kit, settings, grip.transform, corner);
        WireHandle(grip.AddComponent<UIResizeHandle>(), window, corner, mark);

        report.Add($"Added '{GripName}' to '{minimap.name}' ({window.rect.width:0} x {window.rect.height:0}) on its {corner} corner.");
        report.Add($"Min {minSize.x:0} x {minSize.y:0}, max {maxSize.x:0} x {maxSize.y:0}, saved as UISize_{saveKey}.");
        return true;
    }

    // A window in the bottom-right of the screen grows up and left, towards the middle.
    private UIResizeCorner CornerFacingScreenCentre(RectTransform window)
    {
        bool isOnRight = window.anchorMin.x >= 0.5f;
        bool isOnTop = window.anchorMin.y >= 0.5f;
        if (isOnTop) return isOnRight ? UIResizeCorner.BottomLeft : UIResizeCorner.BottomRight;
        return isOnRight ? UIResizeCorner.TopLeft : UIResizeCorner.TopRight;
    }

    // Drawn last, so it sits above the map and gets the drag before the map's own look-around drag.
    private GameObject CreateGrip(UIKitElements kit, RectTransform window, UIResizeCorner corner)
    {
        GameObject grip = kit.Empty(GripName, window);
        grip.transform.SetAsLastSibling();
        Vector2 point = rules.ToPoint(corner);
        kit.Place(grip.transform, point, point, Vector2.zero, new Vector2(GripSize, GripSize));
        Image hitArea = grip.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);
        hitArea.raycastTarget = true;
        return grip;
    }

    // An accent bracket hugging the corner, like the corner of a frame.
    private CanvasGroup CreateMark(UIKitElements kit, UIThemeSettings settings, Transform grip, UIResizeCorner corner)
    {
        GameObject mark = kit.Empty("Mark", grip);
        kit.Stretch(mark.transform, 0f, 0f, 0f, 0f);
        CanvasGroup group = mark.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        Vector2 point = rules.ToPoint(corner);
        CreateLine(kit, settings, mark.transform, "Across", point, new Vector2(MarkLength, MarkThickness));
        CreateLine(kit, settings, mark.transform, "Down", point, new Vector2(MarkThickness, MarkLength));
        return group;
    }

    private void CreateLine(UIKitElements kit, UIThemeSettings settings, Transform parent, string objectName, Vector2 point, Vector2 size)
    {
        GameObject line = kit.Empty(objectName, parent);
        kit.Place(line.transform, point, point, Vector2.zero, size);
        Image image = line.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = settings.DefaultTheme.GetTextColor(UITextColorRole.Accent);

        SerializedObject fields = new SerializedObject(line.AddComponent<ThemedColorImage>());
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "colorRole", (int)UITextColorRole.Accent);
        writer.SetFloat(fields, "alpha", 1f);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void WireHandle(UIResizeHandle handle, RectTransform window, UIResizeCorner corner, CanvasGroup mark)
    {
        SerializedObject fields = new SerializedObject(handle);
        writer.SetObject(fields, "target", window);
        writer.SetEnum(fields, "corner", (int)corner);
        writer.SetVector2(fields, "minSize", minSize);
        writer.SetVector2(fields, "maxSize", maxSize);
        writer.SetString(fields, "saveKey", saveKey);
        writer.SetObject(fields, "mark", mark);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
