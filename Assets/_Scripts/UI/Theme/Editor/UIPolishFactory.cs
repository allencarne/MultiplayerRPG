using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only helper that adds the UI animation components (selection feedback, entrances,
/// staggered pop-ins) with their values set, in scenes or in prefab assets.
/// </summary>
public class UIPolishFactory
{
    public const string FrameName = "Selection Frame";

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;

    public UIPolishFactory(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
    }

    public UISelectionFeedback AddSelectionFeedback(GameObject target, UISelectionFeedbackSettings values)
    {
        if (!target.TryGetComponent(out UISelectionFeedback feedback)) feedback = target.AddComponent<UISelectionFeedback>();
        Graphic frame = values.FrameOutset >= 0f ? CreateFrame(target.transform, values.FrameOutset) : null;

        SerializedObject fields = new SerializedObject(feedback);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "growStyle", (int)values.GrowStyle);
        writer.SetVector2(fields, "growPixels", values.GrowPixels);
        writer.SetFloat(fields, "liftPixels", values.LiftPixels);
        writer.SetFloat(fields, "pressPixels", values.PressPixels);
        writer.SetObject(fields, "selectionFrame", frame);
        writer.SetObject(fields, "hopTarget", values.HopTarget);
        writer.SetObjectArray(fields, "highlightTexts", values.HighlightTexts ?? new Object[0]);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Record(feedback);
        return feedback;
    }

    public UIAppear AddAppear(GameObject target, UIAppearSettings values)
    {
        if (values.Fade && !target.TryGetComponent(out CanvasGroup _)) target.AddComponent<CanvasGroup>();
        if (!target.TryGetComponent(out UIAppear appear)) appear = target.AddComponent<UIAppear>();

        SerializedObject fields = new SerializedObject(appear);
        writer.SetFloat(fields, "delay", values.Delay);
        writer.SetFloat(fields, "duration", values.Duration);
        writer.SetFloat(fields, "hideDuration", values.HideDuration);
        writer.SetFloat(fields, "fromAlpha", 0f);
        writer.SetVector2(fields, "fromOffset", values.FromOffset);
        writer.SetFloat(fields, "fromScale", values.FromScale);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Record(appear);
        return appear;
    }

    /// <summary>A fade-and-slide entrance for an object a layout group positions, such as a list row.</summary>
    public UILayoutAppear AddLayoutAppear(GameObject target, Vector2 fromOffset, float duration, float siblingStagger)
    {
        if (!target.TryGetComponent(out CanvasGroup _)) target.AddComponent<CanvasGroup>();
        if (!target.TryGetComponent(out UILayoutAppear appear)) appear = target.AddComponent<UILayoutAppear>();
        SerializedObject fields = new SerializedObject(appear);
        writer.SetVector2(fields, "fromOffset", fromOffset);
        writer.SetFloat(fields, "duration", duration);
        writer.SetFloat(fields, "siblingStagger", siblingStagger);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Record(appear);
        return appear;
    }

    /// <summary>A springy scale punch, flashing flashTarget's colour if one is given.</summary>
    public UIPunch AddPunch(GameObject target, Graphic flashTarget, float strength)
    {
        if (!target.TryGetComponent(out UIPunch punch)) punch = target.AddComponent<UIPunch>();
        SerializedObject fields = new SerializedObject(punch);
        writer.SetObject(fields, "flashTarget", flashTarget);
        writer.SetFloat(fields, "strength", strength);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Record(punch);
        return punch;
    }

    public UIStaggerChildren AddStagger(GameObject target, float startDelay, float interval)
    {
        if (!target.TryGetComponent(out UIStaggerChildren stagger)) stagger = target.AddComponent<UIStaggerChildren>();
        SerializedObject fields = new SerializedObject(stagger);
        writer.SetFloat(fields, "startDelay", startDelay);
        writer.SetFloat(fields, "interval", interval);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Record(stagger);
        return stagger;
    }

    /// <summary>
    /// Adds selection feedback to a prefab asset, replacing any SelectedOnPointerEnter (the two would
    /// both resize the element). Does nothing if the prefab already has feedback.
    /// </summary>
    /// <returns>A line for the build report.</returns>
    public string PolishPrefabAsset(GameObject prefabAsset, UISelectionFeedbackSettings values)
    {
        string path = AssetDatabase.GetAssetPath(prefabAsset);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<UISelectionFeedback>() != null) return $"Kept {prefabAsset.name} (already has selection feedback).";

            int removed = 0;
            foreach (SelectedOnPointerEnter old in root.GetComponentsInChildren<SelectedOnPointerEnter>(true))
            {
                Object.DestroyImmediate(old);
                removed++;
            }
            AddSelectionFeedback(root, values);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) return $"FAILED to save {prefabAsset.name}.";
            return removed > 0
                ? $"Polished {prefabAsset.name}: replaced SelectedOnPointerEnter with UISelectionFeedback."
                : $"Polished {prefabAsset.name}: added UISelectionFeedback.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // A 9-slice sprite with its centre left out draws just its border: a crisp 1-pixel outline.
    private Graphic CreateFrame(Transform parent, float outset)
    {
        Transform existing = parent.Find(FrameName);
        if (existing != null && existing.TryGetComponent(out Image existingImage)) return existingImage;

        Sprite sprite = theme.GetImageStyle(UIImageRole.Divider).Sprite;
        if (sprite == null || sprite.border == Vector4.zero)
        {
            Debug.LogWarning($"UI Polish: the theme's Divider sprite is missing or not 9-sliced, so '{parent.name}' gets no selection outline.", parent);
            return null;
        }

        GameObject frame = new GameObject(FrameName, typeof(RectTransform));
        frame.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)frame.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-outset, -outset);
        rect.offsetMax = new Vector2(outset, outset);
        rect.SetAsLastSibling();

        Image image = frame.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.fillCenter = false;
        image.raycastTarget = false;
        Color color = theme.GetTextColor(UITextColorRole.Accent);
        color.a = 0f; // Invisible until selected.
        image.color = color;
        return image;
    }

    private void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}
