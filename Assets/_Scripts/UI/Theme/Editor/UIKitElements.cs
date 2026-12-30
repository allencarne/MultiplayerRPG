using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only building blocks for UI migration tools: kit prefab instances, placement in UI pixels,
/// and themed components with the theme's values copied on, so a built prefab looks right in the
/// Editor before the theme loads.
/// </summary>
/// <remarks>Kept between migrations, so each panel's one-time tool stays short.</remarks>
public class UIKitElements
{
    public const string KitFolder = "Assets/Prefabs/UI/Kit";

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;

    public UIKitElements(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
    }

    public UITheme Theme => theme;

    /// <returns>The first kit prefab in the list that is missing, or null if all exist.</returns>
    public string FindMissingKitPrefab(params string[] prefabNames)
    {
        foreach (string prefabName in prefabNames)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + "/" + prefabName + ".prefab") == null) return prefabName;
        }
        return null;
    }

    public GameObject Kit(string prefabName, Transform parent, string objectName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + "/" + prefabName + ".prefab");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = objectName;
        return instance;
    }

    public GameObject Empty(string objectName, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    /// <summary>Top-left corner at (x, y), measured right and down from the parent's top-left.</summary>
    public RectTransform PlaceTopLeft(Component target, float x, float y, float width, float height)
    {
        return Place(target, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));
    }

    /// <summary>Top-right corner at (x, y), measured left and down from the parent's top-right.</summary>
    public RectTransform PlaceTopRight(Component target, float x, float y, float width, float height)
    {
        return Place(target, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-x, -y), new Vector2(width, height));
    }

    /// <summary>Vertically centred, its left edge x pixels from the parent's left.</summary>
    public RectTransform PlaceMiddleLeft(Component target, float x, float width, float height)
    {
        return Place(target, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(width, height));
    }

    /// <summary>Vertically centred, its right edge x pixels from the parent's right.</summary>
    public RectTransform PlaceMiddleRight(Component target, float x, float width, float height)
    {
        return Place(target, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-x, 0f), new Vector2(width, height));
    }

    public RectTransform Place(Component target, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        Record(rect);
        return rect;
    }

    public RectTransform Stretch(Component target, float left, float right, float top, float bottom)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
        Record(rect);
        return rect;
    }

    /// <summary>A kit text with its value, alignment and themed role set. Never blocks clicks.</summary>
    public TMP_Text Text(string kitPrefabName, Transform parent, string objectName, string value,
        UITextStyleRole styleRole, UITextColorRole colorRole, TextAlignmentOptions alignment)
    {
        TMP_Text text = Kit(kitPrefabName, parent, objectName).GetComponent<TMP_Text>();
        text.text = value;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        ThemeText(text, styleRole, colorRole, true);
        return text;
    }

    public Image ThemeImage(GameObject target, UIImageRole role, bool blocksClicks)
    {
        if (!target.TryGetComponent(out Image image)) image = target.AddComponent<Image>();
        if (!target.TryGetComponent(out ThemedImage themed)) themed = target.AddComponent<ThemedImage>();

        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "role", (int)role);
        fields.ApplyModifiedPropertiesWithoutUndo();

        UITheme.ImageStyle style = theme.GetImageStyle(role);
        image.sprite = style.Sprite;
        image.color = style.Color;
        image.type = IsSliced(style.Sprite) ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = blocksClicks;
        Record(image);
        return image;
    }

    /// <summary>Adds or updates the ThemedText on a text, and copies the theme's values onto it.</summary>
    /// <param name="applyColor">False for texts whose colour a script sets, such as stat names.</param>
    public void ThemeText(TMP_Text text, UITextStyleRole styleRole, UITextColorRole colorRole, bool applyColor)
    {
        if (!text.TryGetComponent(out ThemedText themed)) themed = text.gameObject.AddComponent<ThemedText>();

        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "styleRole", (int)styleRole);
        writer.SetEnum(fields, "colorRole", (int)colorRole);
        writer.SetBool(fields, "applyFont", true);
        writer.SetBool(fields, "applySize", true);
        writer.SetBool(fields, "applyColor", applyColor);
        fields.ApplyModifiedPropertiesWithoutUndo();

        UITheme.TextStyle style = theme.GetTextStyle(styleRole);
        if (style.Font != null) text.font = style.Font;
        if (style.Material != null) text.fontSharedMaterial = style.Material;
        if (style.Size > 0f) text.fontSize = style.Size;
        if (applyColor) text.color = theme.GetTextColor(colorRole);
        Record(text);
    }

    /// <summary>Gives an existing button the kit look, keeping its click listeners.</summary>
    public void ThemeButton(Button button)
    {
        if (button.image != null)
        {
            button.image.sprite = theme.ButtonSprite;
            button.image.type = IsSliced(theme.ButtonSprite) ? Image.Type.Sliced : Image.Type.Simple;
            button.image.color = Color.white;
            Record(button.image);
        }

        button.transition = Selectable.Transition.ColorTint;
        button.colors = theme.ButtonColors;
        Record(button);

        if (!button.TryGetComponent(out ThemedButton themed)) themed = button.gameObject.AddComponent<ThemedButton>();
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetBool(fields, "applySprite", true);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Switches a selectable to Automatic navigation, for when its hand-set links point at old positions.</summary>
    public void UseAutomaticNavigation(Selectable selectable)
    {
        Navigation navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        selectable.navigation = navigation;
        Record(selectable);
    }

    // Changes made by script to a prefab instance must be recorded, or Unity can drop them on save.
    public void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private bool IsSliced(Sprite sprite) => sprite != null && sprite.border != Vector4.zero;
}
