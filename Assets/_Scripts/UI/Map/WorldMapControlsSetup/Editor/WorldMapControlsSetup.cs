using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Gives the world map the minimap's look for its controls: the zoom and centre buttons become
/// icon buttons in a small bar, the "Drag to move / Scroll to zoom" hint goes, and the close button
/// becomes the small "X" the other windows use. The buttons are restyled in place, not replaced, so
/// PlayerUI's map first-selected (the Zoom In button) still points at them.
/// Commit first; delete this folder once the map is checked.
/// </summary>
[CreateAssetMenu(fileName = "World Map Controls Setup", menuName = "Scriptable Objects/UI/World Map Controls Setup")]
public class WorldMapControlsSetup : ScriptableObject
{
    private const string DefaultPrefabPath = "Assets/Prefabs/Menus/World Map.prefab";
    private const string IconFolder = "Assets/Art/UI/Map/Smooth/";
    private const string IconName = "Icon";
    private const float ButtonSize = 16f;
    private const float IconSize = 10f;
    private const float Gap = 2f;
    private const float Padding = 3f;
    private const float CloseSize = 14f;

    [SerializeField] private GameObject worldMapPrefab;
    [SerializeField, TextArea(3, 20)] private string lastReport;

    public bool Run()
    {
        StringBuilder report = new StringBuilder();
        if (worldMapPrefab == null) worldMapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultPrefabPath);
        string path = worldMapPrefab != null ? AssetDatabase.GetAssetPath(worldMapPrefab) : null;
        if (string.IsNullOrEmpty(path))
        {
            report.AppendLine($"FAILED: set the World Map prefab (expected at {DefaultPrefabPath}).");
            return Finish(report, false);
        }

        Sprite plus = LoadIcon("Spr_UI_Map_Button_Plus", report);
        Sprite minus = LoadIcon("Spr_UI_Map_Button_Minus", report);
        Sprite locate = LoadIcon("Spr_UI_Map_Button_Locate", report);
        if (plus == null || minus == null || locate == null) return Finish(report, false);

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool isDone = Restyle(root, plus, minus, locate, report);
            if (isDone)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) report.AppendLine($"FAILED to save {path}.");
                isDone = saved;
            }
            return Finish(report, isDone);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Restyle(GameObject root, Sprite plus, Sprite minus, Sprite locate, StringBuilder report)
    {
        WorldMapPanel panel = root.GetComponentInChildren<WorldMapPanel>(true);
        if (panel == null)
        {
            report.AppendLine($"FAILED: couldn't find the WorldMapPanel in {root.name}.");
            return false;
        }
        SerializedObject fields = new SerializedObject(panel);
        Button zoomIn = fields.FindProperty("zoomInButton").objectReferenceValue as Button;
        Button zoomOut = fields.FindProperty("zoomOutButton").objectReferenceValue as Button;
        Button center = fields.FindProperty("centerButton").objectReferenceValue as Button;
        Button close = fields.FindProperty("closeButton").objectReferenceValue as Button;
        if (zoomIn == null || zoomOut == null || center == null)
        {
            report.AppendLine("FAILED: the WorldMapPanel's zoom and centre buttons aren't all set.");
            return false;
        }
        if (zoomIn.transform.Find(IconName) != null)
        {
            report.AppendLine("Stopped: the map's buttons already have icons, so this has already run.");
            return false;
        }

        RectTransform bar = (RectTransform)zoomIn.transform.parent;
        RemoveHint(bar, report);
        // Left to right: centre on me, zoom out, zoom in.
        MakeIconButton(zoomIn, plus, 0);
        MakeIconButton(zoomOut, minus, 1);
        MakeIconButton(center, locate, 2);
        bar.sizeDelta = new Vector2(Padding * 2f + ButtonSize * 3f + Gap * 2f, ButtonSize + Padding * 2f);
        Record(bar);
        report.AppendLine("Turned Zoom In, Zoom Out and Center into icon buttons (the minimap's Plus, Minus and Locate) and shrank their bar to fit.");

        MakeCloseX(close, report);
        return true;
    }

    // The hint is the only text in the bar that isn't inside a button.
    private void RemoveHint(Transform bar, StringBuilder report)
    {
        int removed = 0;
        for (int i = bar.childCount - 1; i >= 0; i--)
        {
            Transform child = bar.GetChild(i);
            if (child.GetComponent<Button>() != null || child.GetComponent<TMP_Text>() == null) continue;
            report.AppendLine($"Removed the '{child.name}' text from the controls.");
            DestroyImmediate(child.gameObject);
            removed++;
        }
        if (removed == 0) report.AppendLine("WARNING: found no hint text next to the buttons. If 'Drag to move' still shows, delete it by hand.");
    }

    // The minimap's look: no button frame, just the icon, which the theme's button colours tint on hover and press.
    private void MakeIconButton(Button button, Sprite sprite, int slotFromRight)
    {
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-Padding - slotFromRight * (ButtonSize + Gap), 0f);
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);
        Record(rect);

        Transform label = button.transform.Find("Label");
        if (label != null) label.gameObject.SetActive(false);

        // Still there to catch clicks, but invisible.
        if (button.TryGetComponent(out Image frame))
        {
            frame.color = Color.clear;
            frame.raycastTarget = true;
            Record(frame);
        }

        Image icon = CreateIcon(button.transform, sprite);
        button.targetGraphic = icon;
        button.transition = Selectable.Transition.ColorTint;
        Record(button);

        // The theme would put its button sprite on the target graphic, which is now the icon.
        if (button.TryGetComponent(out ThemedButton themed))
        {
            SerializedObject themedFields = new SerializedObject(themed);
            themedFields.FindProperty("applySprite").boolValue = false;
            themedFields.ApplyModifiedPropertiesWithoutUndo();
            Record(themed);
        }
    }

    private Image CreateIcon(Transform parent, Sprite sprite)
    {
        GameObject iconObject = new GameObject(IconName, typeof(RectTransform));
        iconObject.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)iconObject.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(IconSize, IconSize);

        Image image = iconObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // The same "X" as the kit windows' close button, a little bigger for a full-screen map.
    private void MakeCloseX(Button close, StringBuilder report)
    {
        if (close == null)
        {
            report.AppendLine("WARNING: the WorldMapPanel has no close button, so it wasn't restyled.");
            return;
        }
        RectTransform rect = (RectTransform)close.transform;
        rect.sizeDelta = new Vector2(CloseSize, CloseSize);
        Record(rect);

        Transform labelTransform = close.transform.Find("Label");
        if (labelTransform != null && labelTransform.TryGetComponent(out TMP_Text label))
        {
            RectTransform labelRect = (RectTransform)labelTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            Record(labelRect);
            label.text = "X";
            label.alignment = TextAlignmentOptions.Center;
            Record(label);
        }
        report.AppendLine($"Made the close button a {CloseSize}x{CloseSize} \"X\" like the other windows.");
    }

    private Sprite LoadIcon(string fileName, StringBuilder report)
    {
        string path = IconFolder + fileName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) report.AppendLine($"FAILED: no sprite at {path}.");
        return sprite;
    }

    // Changes made by script to a prefab instance must be recorded, or Unity can drop them on save.
    private void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private bool Finish(StringBuilder report, bool isDone)
    {
        if (isDone)
        {
            report.AppendLine();
            report.AppendLine("Next: open the World Map prefab and check the bottom-right bar and the X, then in Play Mode zoom, centre and close with them.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(isDone ? "World map controls updated" : "World map controls stopped", lastReport, "OK");
        return isDone;
    }
}
