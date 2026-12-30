using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Builds the UI kit prefabs in Assets/Prefabs/UI/Kit. Each prefab's own values match the given
/// theme, so it looks the same in the Editor as it does in Play Mode.
/// </summary>
public class UIKitPrefabFactory
{
    private const string KitParentFolder = "Assets/Prefabs/UI";
    private const string KitFolderName = "Kit";
    private const string KitFolder = KitParentFolder + "/" + KitFolderName;

    public const string TextName = "Prefab_UI_Kit_Text";
    public const string TextSmallName = "Prefab_UI_Kit_Text_Small";
    public const string TextHeaderName = "Prefab_UI_Kit_Text_Header";
    public const string TextTitleName = "Prefab_UI_Kit_Text_Title";
    public const string PanelName = "Prefab_UI_Kit_Panel";
    public const string PanelInsetName = "Prefab_UI_Kit_Panel_Inset";
    public const string ButtonName = "Prefab_UI_Kit_Button";
    public const string SlotName = "Prefab_UI_Kit_Slot";
    public const string DividerName = "Prefab_UI_Kit_Divider";
    public const string WindowName = "Prefab_UI_Kit_Window";

    private readonly UITheme theme;
    private readonly UIThemeSettings settings;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;
    private Scene workScene;

    public UIKitPrefabFactory(UITheme theme, UIThemeSettings settings, SerializedFieldWriter writer, List<string> report)
    {
        this.theme = theme;
        this.settings = settings;
        this.writer = writer;
        this.report = report;
    }

    public GameObject Load(string prefabName) => AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(prefabName));

    public void Build(Scene scene)
    {
        workScene = scene;
        if (!AssetDatabase.IsValidFolder(KitFolder)) AssetDatabase.CreateFolder(KitParentFolder, KitFolderName);

        GameObject text = BuildIfMissing(TextName, CreateText);
        BuildIfMissing(TextSmallName, () => CreateTextVariant(text, TextSmallName, UITextStyleRole.Small,
            UITextColorRole.Secondary, "Small text", new Vector2(100f, 10f)));
        GameObject header = BuildIfMissing(TextHeaderName, () => CreateTextVariant(text, TextHeaderName,
            UITextStyleRole.Header, UITextColorRole.Primary, "Header", new Vector2(120f, 16f)));
        BuildIfMissing(TextTitleName, () => CreateTextVariant(text, TextTitleName, UITextStyleRole.Title,
            UITextColorRole.Accent, "Title", new Vector2(160f, 20f)));

        GameObject panel = BuildIfMissing(PanelName, CreatePanel);
        BuildIfMissing(PanelInsetName, () => CreatePanelInset(panel));

        GameObject button = BuildIfMissing(ButtonName, () => CreateButton(text));
        BuildIfMissing(SlotName, CreateSlot);
        BuildIfMissing(DividerName, CreateDivider);
        BuildIfMissing(WindowName, () => CreateWindow(panel, header, button));
    }

    private GameObject BuildIfMissing(string prefabName, Func<GameObject> create)
    {
        GameObject existing = Load(prefabName);
        if (existing != null)
        {
            report.Add("Kept existing " + prefabName);
            return existing;
        }

        GameObject root = create();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PathFor(prefabName));
        Object.DestroyImmediate(root);
        report.Add(prefab != null ? "Created " + prefabName : "FAILED to save " + prefabName);
        return prefab;
    }

    private GameObject CreateText()
    {
        GameObject root = CreateUiObject(TextName, new Vector2(100f, 12f), null);
        TextMeshProUGUI text = root.AddComponent<TextMeshProUGUI>();
        text.text = "Text";
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.MidlineLeft;

        ThemedText themed = root.AddComponent<ThemedText>();
        ConfigureThemedText(themed, UITextStyleRole.Body, UITextColorRole.Primary);
        return root;
    }

    private GameObject CreateTextVariant(GameObject basePrefab, string variantName, UITextStyleRole styleRole,
        UITextColorRole colorRole, string sample, Vector2 size)
    {
        GameObject root = InstantiateRoot(basePrefab, variantName);
        SetSize(root, size);
        ConfigureThemedText(root.GetComponent<ThemedText>(), styleRole, colorRole);
        SetText(root, sample);
        return root;
    }

    private GameObject CreatePanel()
    {
        GameObject root = CreateUiObject(PanelName, new Vector2(160f, 100f), null);
        Image image = root.AddComponent<Image>();
        image.raycastTarget = true; // Windows block clicks from reaching whatever is behind them.
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.Panel);
        return root;
    }

    private GameObject CreatePanelInset(GameObject panelPrefab)
    {
        GameObject root = InstantiateRoot(panelPrefab, PanelInsetName);
        SetSize(root, new Vector2(140f, 60f));
        ConfigureThemedImage(root.GetComponent<ThemedImage>(), UIImageRole.PanelInset);
        return root;
    }

    private GameObject CreateButton(GameObject textPrefab)
    {
        GameObject root = CreateUiObject(ButtonName, new Vector2(64f, 14f), null);
        Image image = root.AddComponent<Image>();
        MatchImage(image, theme.ButtonSprite, Color.white);

        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = theme.ButtonColors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        writer.AssignThemeSettings(root.AddComponent<ThemedButton>(), settings);

        GameObject label = InstantiateChild(textPrefab, root.transform, "Label");
        Stretch(label, 2f, 2f, 1f, 1f);
        SetText(label, "Button", TextAlignmentOptions.Center);

        new UIPolishFactory(settings, theme, writer).AddSelectionFeedback(root, new UISelectionFeedbackSettings());
        return root;
    }

    private GameObject CreateSlot()
    {
        GameObject root = CreateUiObject(SlotName, new Vector2(18f, 18f), null);
        root.AddComponent<Image>();
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.Slot);

        GameObject icon = CreateUiObject("Icon", Vector2.zero, root.transform);
        Stretch(icon, 1f, 1f, 1f, 1f);
        Image iconImage = icon.AddComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false; // An Image with no sprite draws a white box; enable it when an icon is set.
        return root;
    }

    private GameObject CreateDivider()
    {
        GameObject root = CreateUiObject(DividerName, new Vector2(100f, 1f), null);
        Image image = root.AddComponent<Image>();
        image.raycastTarget = false;
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.Divider);
        image.type = Image.Type.Simple; // A 1-unit-tall line has no room for 9-slice borders.
        return root;
    }

    private GameObject CreateWindow(GameObject panelPrefab, GameObject headerPrefab, GameObject buttonPrefab)
    {
        GameObject root = InstantiateRoot(panelPrefab, WindowName);
        SetSize(root, new Vector2(200f, 140f));

        GameObject headerBar = CreateHeaderBar(root.transform);
        GameObject title = InstantiateChild(headerPrefab, headerBar.transform, "Title");
        Stretch(title, 4f, 16f, 0f, 0f);
        SetText(title, "Window", TextAlignmentOptions.MidlineLeft);

        CreateCloseButton(buttonPrefab, root.transform);

        GameObject contentArea = CreateUiObject("Content", Vector2.zero, root.transform);
        Stretch(contentArea, 4f, 4f, 18f, 4f);
        return root;
    }

    private GameObject CreateHeaderBar(Transform parent)
    {
        GameObject headerBar = CreateUiObject("HeaderBar", Vector2.zero, parent);
        RectTransform rect = (RectTransform)headerBar.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -2f);
        rect.sizeDelta = new Vector2(-4f, 14f);
        headerBar.AddComponent<Image>().raycastTarget = true;
        ConfigureThemedImage(headerBar.AddComponent<ThemedImage>(), UIImageRole.HeaderBar);
        return headerBar;
    }

    private void CreateCloseButton(GameObject buttonPrefab, Transform parent)
    {
        GameObject close = InstantiateChild(buttonPrefab, parent, "CloseButton");
        RectTransform rect = (RectTransform)close.transform;
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-4f, -4f);
        rect.sizeDelta = new Vector2(10f, 10f);
        Record(rect);

        GameObject label = close.transform.Find("Label").gameObject;
        Stretch(label, 0f, 0f, 0f, 0f);
        SetText(label, "X", TextAlignmentOptions.Center);
    }

    private void ConfigureThemedText(ThemedText themed, UITextStyleRole styleRole, UITextColorRole colorRole)
    {
        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "styleRole", (int)styleRole);
        writer.SetEnum(serialized, "colorRole", (int)colorRole);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        TMP_Text text = themed.GetComponent<TMP_Text>();
        UITheme.TextStyle style = theme.GetTextStyle(styleRole);
        if (style.Font != null) text.font = style.Font;
        if (style.Material != null) text.fontSharedMaterial = style.Material;
        if (style.Size > 0f) text.fontSize = style.Size;
        text.color = theme.GetTextColor(colorRole);
        Record(text);
    }

    private void ConfigureThemedImage(ThemedImage themed, UIImageRole role)
    {
        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "role", (int)role);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        UITheme.ImageStyle style = theme.GetImageStyle(role);
        MatchImage(themed.GetComponent<Image>(), style.Sprite, style.Color);
    }

    private void MatchImage(Image image, Sprite sprite, Color color)
    {
        image.sprite = sprite;
        bool hasBorder = sprite != null && sprite.border != Vector4.zero;
        image.type = hasBorder ? Image.Type.Sliced : Image.Type.Simple;
        image.fillCenter = true;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = color;
        Record(image);
    }

    private void SetText(GameObject target, string value, TextAlignmentOptions? alignment = null)
    {
        TMP_Text text = target.GetComponent<TMP_Text>();
        text.text = value;
        if (alignment.HasValue) text.alignment = alignment.Value;
        Record(text);
    }

    private GameObject CreateUiObject(string objectName, Vector2 size, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)gameObject.transform;
        if (parent != null) rect.SetParent(parent, false);
        rect.sizeDelta = size;
        return gameObject;
    }

    private GameObject InstantiateRoot(GameObject prefab, string objectName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, workScene);
        instance.name = objectName;
        return instance;
    }

    private GameObject InstantiateChild(GameObject prefab, Transform parent, string objectName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = objectName;
        return instance;
    }

    private void SetSize(GameObject target, Vector2 size)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.sizeDelta = size;
        Record(rect);
    }

    private void Stretch(GameObject target, float left, float right, float top, float bottom)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        Record(rect);
    }

    // Changes made by script to a prefab instance must be recorded, or Unity can drop them on save.
    private void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private string PathFor(string prefabName) => KitFolder + "/" + prefabName + ".prefab";
}
