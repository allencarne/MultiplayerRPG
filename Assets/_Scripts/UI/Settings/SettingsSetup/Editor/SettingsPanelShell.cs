using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. The window steps every migrated panel shares: park the old children under a disabled
/// "Legacy UI" object, size the root, and add a kit window that keeps the old close button's click
/// and the old drag. Plus small layout helpers for the settings builders.
/// </summary>
public class SettingsPanelShell
{
    public const string LegacyName = "Legacy UI (old, disabled)";
    public const string WindowObjectName = "Window";

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;

    public SettingsPanelShell(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
    }

    public Color Accent => theme.GetTextColor(UITextColorRole.Accent);
    public Color Disabled => theme.GetTextColor(UITextColorRole.Disabled);

    /// <returns>The new window's content area, title and close button. The close button does what the old one did.</returns>
    public (RectTransform content, TMP_Text title, Button close) Rebuild(RectTransform panel, Vector2 size, string title, StringBuilder report)
    {
        Button oldClose = Find<Button>(panel, "_CloseButton");
        DragUI oldDrag = panel.GetComponentInChildren<DragUI>(true);
        MoveChildrenToLegacy(panel, report);
        PrepareRoot(panel, size, report);

        GameObject window = kit.Kit(UIKitPrefabFactory.WindowName, panel, WindowObjectName);
        kit.Stretch(window.transform, 0f, 0f, 0f, 0f);
        // On the window, not the root: scaling the root would fight UIZoom, as in the other panels.
        polish.AddAppear(window, UIEntranceRole.Window);

        TMP_Text titleText = Find<TMP_Text>(window.transform, "Title");
        if (titleText != null)
        {
            titleText.text = title;
            kit.Record(titleText);
        }
        Button close = Find<Button>(window.transform, "CloseButton");
        CopyClick(oldClose, close, "close button", report);
        AddDrag(panel, Find<RectTransform>(window.transform, "HeaderBar"), oldDrag, report);
        return (Find<RectTransform>(window.transform, "Content"), titleText, close);
    }

    public void CopyClick(Button from, Button to, string label, StringBuilder report)
    {
        if (from == null || to == null)
        {
            report.AppendLine($"WARNING: couldn't copy the old {label}'s click: wire the new one by hand.");
            return;
        }
        SerializedObject source = new SerializedObject(from);
        SerializedObject target = new SerializedObject(to);
        target.CopyFromSerializedProperty(source.FindProperty("m_OnClick"));
        target.ApplyModifiedPropertiesWithoutUndo();
        kit.Record(to);
        report.AppendLine($"Copied the old {label}'s click to the new one.");
    }

    public Image AddImage(Transform parent, string objectName, Sprite sprite, Color color, bool blocksClicks)
    {
        Image image = kit.Empty(objectName, parent).AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = blocksClicks;
        return image;
    }

    public LayoutElement SetLayout(GameObject target, float preferredHeight, float minHeight = -1f, float flexibleHeight = -1f)
    {
        if (!target.TryGetComponent(out LayoutElement layout)) layout = target.AddComponent<LayoutElement>();
        layout.preferredHeight = preferredHeight;
        layout.minHeight = minHeight;
        layout.flexibleHeight = flexibleHeight;
        kit.Record(layout);
        return layout;
    }

    public void IgnoreLayout(GameObject target)
    {
        if (!target.TryGetComponent(out LayoutElement layout)) layout = target.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;
        kit.Record(layout);
    }

    public VerticalLayoutGroup AddColumn(GameObject target, float spacing, RectOffset padding)
    {
        VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = padding ?? new RectOffset();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return layout;
    }

    public void SetButtonLabel(GameObject button, string text)
    {
        TMP_Text label = Find<TMP_Text>(button.transform, "Label");
        if (label == null) return;
        label.text = text;
        kit.Record(label);
    }

    public T Find<T>(Transform root, string objectName) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            if (component.name == objectName) return component;
        }
        return null;
    }

    private void MoveChildrenToLegacy(Transform panel, StringBuilder report)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in panel) children.Add(child);

        Transform legacy = kit.Empty(LegacyName, panel).transform;
        foreach (Transform child in children) child.SetParent(legacy, true);
        legacy.gameObject.SetActive(false);
        report.AppendLine($"{panel.name}: moved {children.Count} old children under '{LegacyName}'.");
    }

    private void PrepareRoot(RectTransform panel, Vector2 size, StringBuilder report)
    {
        panel.sizeDelta = size;
        UIBounceAnimation bounce = panel.GetComponent<UIBounceAnimation>();
        if (bounce != null)
        {
            Object.DestroyImmediate(bounce, true);
            report.AppendLine($"{panel.name}: replaced UIBounceAnimation with the window's UIAppear, like the other panels.");
        }

        // The root's own Image (if any) would draw behind the kit window's frame.
        if (panel.TryGetComponent(out Image rootImage)) rootImage.enabled = false;

        UIZoom zoom = panel.GetComponent<UIZoom>();
        if (zoom == null) return;
        SerializedObject zoomFields = new SerializedObject(zoom);
        writer.SetObject(zoomFields, "uiPanel", panel);
        zoomFields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void AddDrag(RectTransform panel, RectTransform headerBar, DragUI oldDrag, StringBuilder report)
    {
        if (headerBar == null) return;
        DragUI drag = headerBar.gameObject.AddComponent<DragUI>();
        SerializedObject fields = new SerializedObject(drag);
        writer.SetObject(fields, "rect", panel);
        if (oldDrag != null) writer.SetObject(fields, "canvas", new SerializedObject(oldDrag).FindProperty("canvas").objectReferenceValue);
        fields.ApplyModifiedPropertiesWithoutUndo();
        if (oldDrag == null) report.AppendLine($"WARNING: {panel.name} had no DragUI: set the canvas on the HeaderBar's DragUI by hand.");
    }
}
