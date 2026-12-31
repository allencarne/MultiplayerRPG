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

    private const string ResetButtonName = "Reset Size Button";
    private const string ResetIconPath = "Assets/Art/UI/Map/Smooth/Spr_UI_Map_Button_ResetSize.png";
    private const string MatchIconPath = "Assets/Art/UI/Map/Smooth/Spr_UI_Map_Button_Locate.png";
    private const float ButtonGap = 1f;
    // Three buttons at the top of the side bar and two at the bottom need a 63-pixel bar, which sits
    // 3 pixels inside the minimap on each side.
    private const float MinHeightWithResetButton = 70f;

    [Tooltip("The minimap's prefab size is 162 x 92; it becomes the size double-click goes back to.")]
    [SerializeField] private Vector2 minSize = new Vector2(110f, MinHeightWithResetButton);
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
        else EditPrefab(report, minimap => AddGrip(minimap, settings, report));
        ShowReport(report);
    }

    /// <summary>Adds a reset size button under Zoom Out on the minimap's side bar. Needs the grip first.</summary>
    public void AddResetButton()
    {
        List<string> report = new List<string>();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            report.Add("Exit Play Mode first.");
        }
        else
        {
            Sprite icon = PrepareResetIcon(report);
            if (icon != null) EditPrefab(report, minimap => AddResetButton(minimap, icon, report));
        }
        ShowReport(report);
    }

    private void ShowReport(List<string> report)
    {
        lastReport = string.Join("\n", report);
        EditorUtility.DisplayDialog(DialogTitle, lastReport, "OK");
    }

    // Saves the prefab only if the edit says it changed something.
    private void EditPrefab(List<string> report, System.Func<MinimapPanel, bool> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            MinimapPanel minimap = FindDesktopMinimap(root, report);
            if (minimap == null || !edit(minimap)) return;
            bool isSaved = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath) != null;
            report.Add(isSaved ? "Saved " + PlayerPrefabPath : "FAILED to save " + PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The icon file was drawn outside Unity, so it imports as a plain texture until given the other icons' settings.
    private Sprite PrepareResetIcon(List<string> report)
    {
        TextureImporter icon = AssetImporter.GetAtPath(ResetIconPath) as TextureImporter;
        if (icon == null)
        {
            report.Add($"Can't find {ResetIconPath}. Nothing changed.");
            return null;
        }
        TextureImporter match = AssetImporter.GetAtPath(MatchIconPath) as TextureImporter;
        if (match != null)
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            match.ReadTextureSettings(settings);
            icon.SetTextureSettings(settings);
            icon.textureCompression = match.textureCompression;
        }
        else
        {
            report.Add($"Can't find {MatchIconPath} to copy import settings from; importing the icon as a plain sprite.");
            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
        }
        icon.SaveAndReimport();

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ResetIconPath);
        report.Add(sprite != null ? "Imported the reset icon as a sprite, like the other minimap icons." : "The reset icon didn't import as a sprite. Nothing changed.");
        return sprite;
    }

    // A copy of Zoom Out, so it matches the other side bar buttons exactly, with the reset icon.
    private bool AddResetButton(MinimapPanel minimap, Sprite icon, List<string> report)
    {
        SerializedObject panel = new SerializedObject(minimap);
        if (panel.FindProperty("resetSizeButton").objectReferenceValue != null)
        {
            report.Add($"'{minimap.name}' already has a reset size button. Nothing changed.");
            return false;
        }
        UIResizeHandle handle = minimap.GetComponentInChildren<UIResizeHandle>(true);
        Button zoomOut = panel.FindProperty("zoomOutButton").objectReferenceValue as Button;
        if (handle == null || zoomOut == null)
        {
            report.Add(handle == null ? "The minimap has no resize grip yet. Press Add Minimap Resize Grip first." : "MinimapPanel has no Zoom Out button to copy. Nothing changed.");
            return false;
        }

        Button button = CopyButton(zoomOut, icon, report);
        writer.SetObject(panel, "resetSizeButton", button);
        writer.SetObject(panel, "resizeHandle", handle);
        panel.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Added '{ResetButtonName}' under '{zoomOut.name}' and wired it to the resize grip.");
        RaiseMinHeight(handle, report);
        return true;
    }

    private Button CopyButton(Button zoomOut, Sprite icon, List<string> report)
    {
        GameObject copy = Object.Instantiate(zoomOut.gameObject, zoomOut.transform.parent);
        copy.name = ResetButtonName;
        copy.transform.SetSiblingIndex(zoomOut.transform.GetSiblingIndex() + 1);
        RectTransform zoomRect = (RectTransform)zoomOut.transform;
        ((RectTransform)copy.transform).anchoredPosition = zoomRect.anchoredPosition - new Vector2(0f, zoomRect.sizeDelta.y + ButtonGap);

        Button button = copy.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent(); // MinimapPanel adds its listener in code.
        Transform iconObject = copy.transform.Find("Icon");
        if (iconObject != null && iconObject.TryGetComponent(out Image image)) image.sprite = icon;
        else report.Add("WARNING: the copied button has no 'Icon' image, so it shows Zoom Out's icon. Set it by hand.");
        return button;
    }

    // The side bar needs more height with a third top button, or it overlaps the bottom ones.
    private void RaiseMinHeight(UIResizeHandle handle, List<string> report)
    {
        Vector2 oldMin = handle.MinSize;
        if (oldMin.y >= MinHeightWithResetButton) return;
        SerializedObject fields = new SerializedObject(handle);
        writer.SetVector2(fields, "minSize", new Vector2(oldMin.x, MinHeightWithResetButton));
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Raised the minimap's minimum height from {oldMin.y:0} to {MinHeightWithResetButton:0}, so the side bar's buttons don't overlap.");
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
