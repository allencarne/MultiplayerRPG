using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only helpers that create themed UI objects in a scene from the UI kit prefabs.
/// Every value is set to match the theme, so the scene looks the same in the Editor as in Play Mode.
/// </summary>
public class CharacterSelectUIElements
{
    public const string KitFolder = "Assets/Prefabs/UI/Kit";

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;

    public CharacterSelectUIElements(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
    }

    public UITheme Theme => theme;

    public GameObject LoadKit(string prefabName)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + "/" + prefabName + ".prefab");
    }

    public GameObject Kit(string prefabName, Transform parent, string objectName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(LoadKit(prefabName), parent);
        instance.name = objectName;
        return instance;
    }

    public GameObject KitText(string prefabName, Transform parent, string objectName, string value,
        TextAlignmentOptions alignment)
    {
        GameObject instance = Kit(prefabName, parent, objectName);
        SetText(instance, value, alignment);
        return instance;
    }

    public GameObject Empty(string objectName, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    public RectTransform Place(GameObject target, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        Record(rect);
        return rect;
    }

    public RectTransform Stretch(GameObject target, float left, float right, float top, float bottom)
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

    /// <summary>Full height, fixed width, pinned at anchorX (0 = left edge, 0.5 = centre, 1 = right edge).</summary>
    public RectTransform Column(GameObject target, float anchorX, float width)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = new Vector2(anchorX, 0f);
        rect.anchorMax = new Vector2(anchorX, 1f);
        rect.pivot = new Vector2(anchorX, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, 0f);
        rect.localScale = Vector3.one;
        Record(rect);
        return rect;
    }

    public TMP_Text SetText(GameObject target, string value, TextAlignmentOptions alignment)
    {
        TMP_Text text = target.GetComponent<TMP_Text>();
        text.text = value;
        text.alignment = alignment;
        Record(text);
        return text;
    }

    public void SetButtonLabel(GameObject button, string value)
    {
        Transform label = button.transform.Find("Label");
        if (label == null)
        {
            Debug.LogError($"Character Select UI Builder: '{button.name}' has no 'Label' child.", button);
            return;
        }
        SetText(label.gameObject, value, TextAlignmentOptions.Center);
    }

    public Image AddThemedImage(GameObject target, UIImageRole role, float pixelsPerUnitMultiplier = 1f)
    {
        if (!target.TryGetComponent(out Image image)) image = target.AddComponent<Image>();
        if (!target.TryGetComponent(out ThemedImage themed)) themed = target.AddComponent<ThemedImage>();

        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "role", (int)role);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        UITheme.ImageStyle style = theme.GetImageStyle(role);
        image.sprite = style.Sprite;
        image.color = style.Color;
        image.type = style.Sprite != null && style.Sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
        Record(image);
        return image;
    }

    public Image AddPlainImage(GameObject target, Color color, bool blocksClicks)
    {
        Image image = target.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = blocksClicks;
        return image;
    }

    public TextMeshProUGUI AddThemedText(GameObject target, UITextStyleRole styleRole, UITextColorRole colorRole)
    {
        TextMeshProUGUI text = target.AddComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        ThemeText(text, styleRole, colorRole, true);
        return text;
    }

    /// <summary>Adds or updates the ThemedText on a text, and copies the theme's values onto it.</summary>
    public void ThemeText(TMP_Text text, UITextStyleRole styleRole, UITextColorRole colorRole, bool applyColor)
    {
        if (!text.TryGetComponent(out ThemedText themed)) themed = text.gameObject.AddComponent<ThemedText>();

        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "styleRole", (int)styleRole);
        writer.SetEnum(serialized, "colorRole", (int)colorRole);
        writer.SetBool(serialized, "applyColor", applyColor);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        UITheme.TextStyle style = theme.GetTextStyle(styleRole);
        if (style.Font != null) text.font = style.Font;
        if (style.Material != null) text.fontSharedMaterial = style.Material;
        if (style.Size > 0f) text.fontSize = style.Size;
        text.color = theme.GetTextColor(colorRole);
        Record(text);
        Record(themed);
    }

    public void AddThemedButton(Button button, bool applySprite)
    {
        button.transition = Selectable.Transition.ColorTint;
        button.colors = theme.ButtonColors;

        ThemedButton themed = button.gameObject.AddComponent<ThemedButton>();
        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetBool(serialized, "applySprite", applySprite);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Record(button);
    }

    /// <summary>A theme header bar with a label, sized for use inside a vertical layout group.</summary>
    public GameObject SectionHeader(Transform parent, string label, float height)
    {
        GameObject header = Empty(label + " Header", parent);
        AddThemedImage(header, UIImageRole.HeaderBar);
        header.GetComponent<Image>().raycastTarget = false;

        LayoutElement layout = header.AddComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        GameObject title = KitText(UIKitPrefabFactory.TextName, header.transform, "Title", label,
            TextAlignmentOptions.MidlineLeft);
        Stretch(title, 3f, 3f, 0f, 0f);
        return header;
    }

    // Changes made by script to a prefab instance must be recorded, or Unity can drop them on save.
    public void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}
