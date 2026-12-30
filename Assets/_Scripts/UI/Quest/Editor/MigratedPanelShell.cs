using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. The steps both the Quest Info and Dialogue panels share: park the old children under a
/// disabled "Legacy UI" object, size the root, and add a kit window that keeps the old close
/// button's click and the old drag.
/// </summary>
public class MigratedPanelShell
{
    public const string LegacyName = "Legacy UI (old, disabled)";
    public const string WindowObjectName = "Window";
    public const string OldWindowName = "Window (old)";
    public const string PreviewRigPath = "Assets/Prefabs/Prefab_PlayerPreview.prefab";
    // Texture pixels per world unit on the preview rig, so a portrait's texture matches its image 1:1.
    private const float RigPixelsPerUnit = 32f;

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;

    public MigratedPanelShell(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
    }

    /// <summary>The parts of a kit window the builders fill in.</summary>
    public struct Window
    {
        public RectTransform Content;
        public TMP_Text Title;
        public Button CloseButton;
    }

    /// <summary>
    /// The first time, parks the old children under Legacy UI. On later runs (layout tweaks), renames
    /// the current window to "Window (old)" so its buttons' clicks can be copied; call RemoveOldWindow
    /// once the builder has copied what it needs.
    /// </summary>
    /// <returns>The new window. Its close button does what the old one did.</returns>
    public Window Rebuild(RectTransform panel, Vector2 size, Vector2? position, string title, StringBuilder report)
    {
        Transform existing = panel.Find(WindowObjectName);
        Transform searchRoot = existing != null ? existing : panel;
        Button oldClose = Find<Button>(searchRoot, existing != null ? "CloseButton" : "_CloseButton");
        DragUI oldDrag = searchRoot.GetComponentInChildren<DragUI>(true);
        if (existing != null) existing.name = OldWindowName;
        else MoveChildrenToLegacy(panel, report);
        PrepareRoot(panel, size, position, report);

        GameObject window = kit.Kit(UIKitPrefabFactory.WindowName, panel, WindowObjectName);
        kit.Stretch(window.transform, 0f, 0f, 0f, 0f);
        // On the window, not the root: scaling the root would fight UIZoom, as in the Inventory.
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

    /// <returns>Where to look for the old panel's buttons: the previous window on a rebuild, else the whole panel.</returns>
    public Transform FindOldButtonRoot(Transform panel)
    {
        Transform existing = panel.Find(WindowObjectName);
        return existing != null ? existing : panel;
    }

    public void RemoveOldWindow(Transform panel, StringBuilder report)
    {
        Transform old = panel.Find(OldWindowName);
        if (old == null) return;
        Object.DestroyImmediate(old.gameObject);
        report.AppendLine($"{panel.name}: replaced the previous window with the rebuilt one.");
    }

    /// <summary>
    /// An NPC portrait: a frame with a live close-up from the preview rig, a spot for a hand-drawn
    /// portrait, the name's first letter as a fallback, and a class badge in the corner.
    /// </summary>
    /// <param name="inset">Gap between the frame and the picture. The picture's size sets the camera's zoom.</param>
    /// <param name="cameraHeight">Where the camera points, in world units above the feet. The head is at about 1.65.</param>
    /// <param name="rigWorldPosition">Unique per portrait, far from the level and other previews.</param>
    public NPCPortraitUI BuildPortrait(Transform parent, string objectName, float size, float inset, float cameraHeight, Vector3 rigWorldPosition, StringBuilder report)
    {
        GameObject frame = kit.Kit(UIKitPrefabFactory.PanelInsetName, parent, objectName);
        kit.PlaceTopLeft(frame.transform, 0f, 0f, size, size);

        GameObject live = kit.Empty("Live View", frame.transform);
        kit.Stretch(live.transform, inset, inset, inset, inset);
        RawImage rawImage = live.AddComponent<RawImage>();
        rawImage.raycastTarget = false;
        PlayerPreviewDisplay display = live.AddComponent<PlayerPreviewDisplay>();
        PlayerPreviewRig rig = AssetDatabase.LoadAssetAtPath<PlayerPreviewRig>(PreviewRigPath);
        if (rig == null) report.AppendLine($"WARNING: no PlayerPreviewRig at {PreviewRigPath}: set the portrait's Rig Prefab by hand.");

        SerializedObject displayFields = new SerializedObject(display);
        writer.SetObject(displayFields, "rigPrefab", rig);
        displayFields.FindProperty("rigWorldPosition").vector3Value = rigWorldPosition;
        writer.SetBool(displayFields, "overridesFraming", true);
        writer.SetFloat(displayFields, "cameraHeight", cameraHeight);
        writer.SetFloat(displayFields, "orthographicSize", (size - inset * 2f) / (2f * RigPixelsPerUnit));
        displayFields.ApplyModifiedPropertiesWithoutUndo();

        Image custom = AddImage(frame.transform, "Custom Portrait", null, Color.white, false);
        kit.Stretch(custom.transform, inset, inset, inset, inset);
        custom.preserveAspect = true;
        custom.enabled = false;

        TMP_Text initial = kit.Text(UIKitPrefabFactory.TextTitleName, frame.transform, "Initial", "A", UITextStyleRole.Title, UITextColorRole.Accent, TextAlignmentOptions.Center);
        kit.Stretch(initial, 0f, 0f, 0f, 0f);
        initial.gameObject.SetActive(false);

        Image badge = AddImage(frame.transform, "Class Badge", null, Color.white, false);
        kit.Place(badge, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(3f, -3f), new Vector2(12f, 12f));
        badge.preserveAspect = true;
        badge.gameObject.SetActive(false);

        NPCPortraitUI portrait = frame.AddComponent<NPCPortraitUI>();
        SerializedObject fields = new SerializedObject(portrait);
        writer.SetObject(fields, "liveView", display);
        writer.SetObject(fields, "customImage", custom);
        writer.SetObject(fields, "initialText", initial);
        writer.SetObject(fields, "classBadge", badge);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return portrait;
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

    public void AddPulse(Image target, float speed, float minAlpha, float maxAlpha)
    {
        UIPulse pulse = target.gameObject.AddComponent<UIPulse>();
        SerializedObject fields = new SerializedObject(pulse);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "target", target);
        writer.SetEnum(fields, "colorRole", (int)UITextColorRole.Accent);
        writer.SetFloat(fields, "speed", speed);
        writer.SetFloat(fields, "minAlpha", minAlpha);
        writer.SetFloat(fields, "maxAlpha", maxAlpha);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A small selectable that only shows feedback: for reward slots and similar.</summary>
    public Button AddQuietButton(GameObject target, Graphic targetGraphic, bool withFeedback)
    {
        Button button = target.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = targetGraphic;
        if (withFeedback)
        {
            // Scale, not size: pooled slots move inside layout groups after they're made.
            polish.AddSelectionFeedback(target, new UISelectionFeedbackSettings
            {
                GrowStyle = UIGrowStyle.Scale,
                GrowPixels = new Vector2(2f, 2f),
                LiftPixels = 0f,
                PressPixels = 1f,
                FrameOutset = 1f,
            });
        }
        return button;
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

    public Color Accent => theme.GetTextColor(UITextColorRole.Accent);
    public Color Disabled => theme.GetTextColor(UITextColorRole.Disabled);

    private void MoveChildrenToLegacy(Transform panel, StringBuilder report)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in panel) children.Add(child);

        Transform legacy = kit.Empty(LegacyName, panel).transform;
        foreach (Transform child in children) child.SetParent(legacy, true);
        legacy.gameObject.SetActive(false);
        report.AppendLine($"{panel.name}: moved {children.Count} old children under '{LegacyName}'.");
    }

    private void PrepareRoot(RectTransform panel, Vector2 size, Vector2? position, StringBuilder report)
    {
        panel.sizeDelta = size;
        if (position.HasValue) panel.anchoredPosition = position.Value;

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
