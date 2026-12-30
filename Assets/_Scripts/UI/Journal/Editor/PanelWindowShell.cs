using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Shared steps for building the Journal and the HUD tracker: park a panel's old children
/// under a disabled "Legacy UI" object (or, on a later run, swap out the previous window), add a kit
/// window that keeps the old close click and drag, and small layout helpers.
/// </summary>
public class PanelWindowShell
{
    public const string LegacyName = "Legacy UI (old, disabled)";
    public const string WindowObjectName = "Window";
    public const string OldWindowName = "Window (old)";

    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;

    public PanelWindowShell(UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish)
    {
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
    }

    public struct Window
    {
        public RectTransform Content;
        public TMP_Text Title;
        public Button CloseButton;
    }

    public Color Accent => theme.GetTextColor(UITextColorRole.Accent);
    public Color Disabled => theme.GetTextColor(UITextColorRole.Disabled);
    public Color Highlight => theme.ButtonColors.highlightedColor;

    /// <summary>
    /// The first time, parks the old children under Legacy UI. On a later run, renames the current
    /// window to "Window (old)"; call RemoveOldWindow once everything is wired.
    /// </summary>
    public Window Rebuild(RectTransform panel, Vector2 size, string title, StringBuilder report)
    {
        Transform existing = panel.Find(WindowObjectName);
        Transform searchRoot = existing != null ? existing : panel;
        Button oldClose = Find<Button>(searchRoot, existing != null ? "CloseButton" : "_CloseButton");
        DragUI oldDrag = searchRoot.GetComponentInChildren<DragUI>(true);
        if (existing != null) existing.name = OldWindowName;
        else MoveChildrenToLegacy(panel, report);
        PrepareRoot(panel, size, report);

        GameObject window = kit.Kit(UIKitPrefabFactory.WindowName, panel, WindowObjectName);
        kit.Stretch(window.transform, 0f, 0f, 0f, 0f);
        // On the window, not the root: scaling the root would fight UIZoom.
        polish.AddAppear(window, new UIAppearSettings { FromOffset = new Vector2(0f, -6f), FromScale = 0.94f });

        Window result = new Window
        {
            Content = Find<RectTransform>(window.transform, "Content"),
            Title = Find<TMP_Text>(window.transform, "Title"),
            CloseButton = Find<Button>(window.transform, "CloseButton"),
        };
        if (result.Title != null)
        {
            result.Title.text = title;
            kit.Record(result.Title);
        }
        CopyClick(oldClose, result.CloseButton, "close button", report);
        AddDrag(panel, Find<RectTransform>(window.transform, "HeaderBar"), oldDrag, report);
        return result;
    }

    public void RemoveOldWindow(Transform panel, StringBuilder report)
    {
        Transform old = panel.Find(OldWindowName);
        if (old == null) return;
        Object.DestroyImmediate(old.gameObject);
        report.AppendLine($"{panel.name}: replaced the previous window with the rebuilt one.");
    }

    public void MoveChildrenToLegacy(Transform parent, StringBuilder report)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in parent) children.Add(child);
        if (children.Count == 0) return;

        Transform legacy = kit.Empty(LegacyName, parent).transform;
        foreach (Transform child in children) child.SetParent(legacy, true);
        legacy.gameObject.SetActive(false);
        report.AppendLine($"{parent.name}: moved {children.Count} old children under '{LegacyName}'.");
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
        GameObject child = kit.Empty(objectName, parent);
        Image image = child.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = blocksClicks;
        return image;
    }

    /// <summary>A thin bar with a fill stretched from the left through its right anchor.</summary>
    public RectTransform AddBar(Transform parent, string objectName, float height, Color fillColor)
    {
        Color trackColor = Disabled;
        trackColor.a = 0.45f;
        Image track = AddImage(parent, objectName, null, trackColor, false);
        SetLayout(track.gameObject, height);
        Image fill = AddImage(track.transform, "Fill", null, fillColor, false);
        RectTransform fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.5f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        return fillRect;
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

    public HorizontalLayoutGroup AddRow(GameObject target, float spacing)
    {
        HorizontalLayoutGroup layout = target.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return layout;
    }

    /// <summary>
    /// A clickable strip with no frame: invisible until hovered or selected, then a soft highlight.
    /// For list rows, section headings and the tracker's quest names.
    /// </summary>
    public Button AddStripButton(GameObject target)
    {
        if (!target.TryGetComponent(out Image background)) background = target.AddComponent<Image>();
        background.sprite = null;
        background.color = Color.white;
        background.raycastTarget = true;

        Button button = target.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        Color highlight = Highlight;
        button.colors = new ColorBlock
        {
            normalColor = new Color(1f, 1f, 1f, 0f),
            highlightedColor = new Color(highlight.r, highlight.g, highlight.b, 0.16f),
            pressedColor = new Color(highlight.r, highlight.g, highlight.b, 0.28f),
            selectedColor = new Color(highlight.r, highlight.g, highlight.b, 0.16f),
            disabledColor = new Color(1f, 1f, 1f, 0f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f,
        };
        return button;
    }

    public void SetButtonLabel(GameObject button, string text)
    {
        TMP_Text label = Find<TMP_Text>(button.transform, "Label");
        if (label == null) return;
        label.text = text;
        kit.Record(label);
    }

    /// <summary>A Panel_Inset that scrolls a wrapping text, with an auto-hiding scrollbar.</summary>
    public (TMP_Text text, ScrollRect scroll) BuildStory(Transform parent, float preferredHeight, float minHeight)
    {
        GameObject story = kit.Kit(UIKitPrefabFactory.PanelInsetName, parent, "Story");
        SetLayout(story, preferredHeight, minHeight, 1f);

        RectTransform viewport = (RectTransform)kit.Empty("Viewport", story.transform).transform;
        kit.Stretch(viewport, 4f, 8f, 3f, 3f);
        viewport.gameObject.AddComponent<RectMask2D>();
        // Invisible, so the mouse wheel scrolls anywhere over the text.
        Image wheelTarget = viewport.gameObject.AddComponent<Image>();
        wheelTarget.color = Color.clear;

        TMP_Text text = kit.Text(UIKitPrefabFactory.TextName, viewport, "Story Text", "Quest story.", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(0f, 12f);
        ContentSizeFitter fitter = text.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        kit.Record(text);

        ScrollRect scroll = AddScroll(story, viewport, textRect);
        scroll.verticalScrollbar = BuildScrollbar(story.transform);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (text, scroll);
    }

    /// <summary>A Panel_Inset with a scrolling column for list entries (laid out by a vertical layout).</summary>
    public RectTransform BuildScrollList(Transform parent, string objectName)
    {
        GameObject list = kit.Kit(UIKitPrefabFactory.PanelInsetName, parent, objectName);
        RectTransform viewport = (RectTransform)kit.Empty("Viewport", list.transform).transform;
        kit.Stretch(viewport, 2f, 6f, 2f, 2f);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image wheelTarget = viewport.gameObject.AddComponent<Image>();
        wheelTarget.color = Color.clear;

        GameObject content = kit.Empty("Content", viewport);
        RectTransform contentRect = (RectTransform)content.transform;
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;
        AddColumn(content, 1f, new RectOffset(1, 1, 1, 1));
        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = AddScroll(list, viewport, contentRect);
        scroll.verticalScrollbar = BuildScrollbar(list.transform);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return contentRect;
    }

    public T Find<T>(Transform root, string objectName) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            if (component.name == objectName) return component;
        }
        return null;
    }

    private ScrollRect AddScroll(GameObject target, RectTransform viewport, RectTransform content)
    {
        ScrollRect scroll = target.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 10f;
        return scroll;
    }

    private Scrollbar BuildScrollbar(Transform parent)
    {
        GameObject bar = kit.Empty("Scrollbar", parent);
        RectTransform rect = (RectTransform)bar.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(-5f, 3f);
        rect.offsetMax = new Vector2(-2f, -3f);
        Color trackColor = Disabled;
        trackColor.a = 0.35f;
        Image track = bar.AddComponent<Image>();
        track.color = trackColor;

        GameObject area = kit.Empty("Sliding Area", bar.transform);
        kit.Stretch(area.transform, 0f, 0f, 0f, 0f);
        Image handle = AddImage(area.transform, "Handle", null, Color.white, true);
        kit.Stretch(handle.transform, 0f, 0f, 0f, 0f);

        Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
        scrollbar.handleRect = (RectTransform)handle.transform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = theme.ButtonColors;
        colors.normalColor = Accent * new Color(1f, 1f, 1f, 0.6f);
        scrollbar.colors = colors;
        // Scrollbars are for the mouse; controllers move through the list itself.
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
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
