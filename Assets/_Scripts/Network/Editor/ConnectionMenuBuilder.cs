using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-time setup for the connection menu in the Beach scene:
/// 1. Creates the ConnectionSettings asset if it doesn't exist.
/// 2. Adds GameConnectionManager to the NetworkManager and wires ServerStartup.
/// 3. Removes the old ClientJoin / SessionManager components and their two buttons.
/// 4. Builds the new menu under Canvas_Menu.
/// Everything is one undo step (Ctrl+Z). Running it again rebuilds the menu from scratch.
/// </summary>
/// <remarks>Editor-only tooling. MenuItem requires static methods.</remarks>
public static class ConnectionMenuBuilder
{
    private const string MenuPath = "Tools/Multiplayer/Build Connection Menu";
    private const string CanvasName = "Canvas_Menu";
    private const string MenuName = "ConnectionMenu";

    private const string SettingsFolder = "Assets/ScriptableObjects/Network";
    private const string SettingsPath = SettingsFolder + "/ConnectionSettings.asset";

    private const string FontPath = "Assets/TextMesh Pro/Fonts/Font_Retro Gaming SDF.asset";
    private const string PanelSpritePath = "Assets/Art/Misc/9Slice/Spr_9Slice_Brown.png";
    private const string PrimaryButtonSpritePath = "Assets/Art/Misc/9Slice/Spr_9Slice_LimeGreen_Dark.png";
    private const string SecondaryButtonSpritePath = "Assets/Art/Misc/9Slice/Spr_9Slice_Brown.png";
    private const string PlainSpritePath = "Assets/Art/Misc/9Slice/9Slice_White.png";

    private static readonly string[] LegacyComponentNames = { "ClientJoin", "SessionManager" };

    private static readonly Color TitleColor = new Color(1f, 0.93f, 0.74f);
    private static readonly Color SubtleTextColor = new Color(0.86f, 0.8f, 0.7f, 0.85f);
    private static readonly Color DividerColor = new Color(1f, 1f, 1f, 0.18f);
    private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.4f);
    private static readonly Color PanelTint = new Color(0.82f, 0.82f, 0.82f, 1f);

    [MenuItem(MenuPath)]
    private static void Build()
    {
        NetworkManager networkManager = FindNetworkManager();
        GameObject canvas = FindSceneObject(CanvasName);

        if (networkManager == null || canvas == null)
        {
            EditorUtility.DisplayDialog("Build Connection Menu",
                "Open the Beach scene first. It needs a NetworkManager and a '" + CanvasName + "' object.", "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Connection Menu");

        ConnectionSettings settings = LoadOrCreateSettings();
        GameConnectionManager connectionManager = SetUpNetworkObject(networkManager, settings);
        RemoveLegacySetup(networkManager.gameObject);
        GameObject menu = BuildMenu(canvas.transform, connectionManager);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(canvas.scene);
        Selection.activeGameObject = menu;
        EditorGUIUtility.PingObject(menu);

        Debug.Log("Connection menu built. Review it, then save the scene (Ctrl+S). Ctrl+Z undoes everything.", menu);
    }

    #region Setup

    private static ConnectionSettings LoadOrCreateSettings()
    {
        ConnectionSettings settings = AssetDatabase.LoadAssetAtPath<ConnectionSettings>(SettingsPath);
        if (settings != null)
        {
            return settings;
        }

        if (!AssetDatabase.IsValidFolder(SettingsFolder))
        {
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Network");
        }

        settings = ScriptableObject.CreateInstance<ConnectionSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        AssetDatabase.SaveAssets();
        return settings;
    }

    private static GameConnectionManager SetUpNetworkObject(NetworkManager networkManager, ConnectionSettings settings)
    {
        GameObject owner = networkManager.gameObject;

        GameConnectionManager connectionManager = owner.GetComponent<GameConnectionManager>();
        if (connectionManager == null)
        {
            connectionManager = Undo.AddComponent<GameConnectionManager>(owner);
        }

        AssignReferences(connectionManager, ("networkManager", networkManager), ("settings", settings));

        ServerStartup serverStartup = owner.GetComponent<ServerStartup>();
        if (serverStartup != null)
        {
            AssignReferences(serverStartup, ("networkManager", networkManager), ("settings", settings));
        }
        else
        {
            Debug.LogWarning($"{owner.name}: No ServerStartup found. The dedicated server build won't start.", owner);
        }

        return connectionManager;
    }

    /// <summary>
    /// Removes the old Lobby/Relay scripts from the NetworkManager, and the buttons they used.
    /// The script files themselves are left in the project.
    /// </summary>
    private static void RemoveLegacySetup(GameObject networkObject)
    {
        foreach (MonoBehaviour component in networkObject.GetComponents<MonoBehaviour>())
        {
            if (component == null || System.Array.IndexOf(LegacyComponentNames, component.GetType().Name) < 0)
            {
                continue;
            }

            SerializedProperty playButton = new SerializedObject(component).FindProperty("playButton");
            if (playButton != null && playButton.objectReferenceValue is GameObject legacyButton)
            {
                Undo.DestroyObjectImmediate(legacyButton);
            }

            Undo.DestroyObjectImmediate(component);
        }
    }

    #endregion

    #region Menu hierarchy

    private static GameObject BuildMenu(Transform canvas, GameConnectionManager connectionManager)
    {
        Transform existing = canvas.Find(MenuName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite panelSprite = LoadSprite(PanelSpritePath);
        Sprite primarySprite = LoadSprite(PrimaryButtonSpritePath);
        Sprite secondarySprite = LoadSprite(SecondaryButtonSpritePath);
        Sprite plainSprite = LoadSprite(PlainSpritePath);

        GameObject root = CreateUiObject(MenuName, canvas);
        Stretch(root.GetComponent<RectTransform>());
        CanvasGroup canvasGroup = root.AddComponent<CanvasGroup>();
        ServerStatusMonitor statusMonitor = root.AddComponent<ServerStatusMonitor>();
        ConnectionMenu menu = root.AddComponent<ConnectionMenu>();

        Image backdrop = CreateImage("Backdrop", root.transform, null, BackdropColor);
        Stretch(backdrop.rectTransform);

        Image panel = CreateImage("Panel", root.transform, panelSprite, PanelTint);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(300f, 0f);
        AddVerticalLayout(panel.gameObject);

        CreateText("Title", panel.transform, "Choose Your World", 18, font, TitleColor, FontStyles.Bold, 22);
        CreateText("Subtitle", panel.transform, "How do you want to play?", 9, font, SubtleTextColor, FontStyles.Normal, 12);
        CreateDivider(panel.transform, plainSprite);

        (TextMeshProUGUI statusText, Image indicator) = CreateStatusRow(panel.transform, font, plainSprite);

        Button dedicatedButton = CreateButton("DedicatedButton", panel.transform, "Join Server", primarySprite, font);
        CreateText("DedicatedHint", panel.transform, "The always-on world", 8, font, SubtleTextColor, FontStyles.Italic, 10);
        Button hostedButton = CreateButton("HostedButton", panel.transform, "Host / Join Test Game", secondarySprite, font);
        CreateText("HostedHint", panel.transform, "First player hosts, others join", 8, font, SubtleTextColor, FontStyles.Italic, 10);

        TextMeshProUGUI message = CreateText("Message", panel.transform, string.Empty, 9, font, Color.white, FontStyles.Normal, 12);
        message.textWrappingMode = TextWrappingModes.Normal;

        TextMeshProUGUI version = CreateText("Version", root.transform, "v1.0", 8, font, SubtleTextColor, FontStyles.Normal, 0);
        PinToBottomRight(version.rectTransform);

        AssignReferences(statusMonitor, ("connectionManager", connectionManager));
        AssignReferences(menu,
            ("connectionManager", connectionManager),
            ("statusMonitor", statusMonitor),
            ("canvasGroup", canvasGroup),
            ("panel", panelRect),
            ("dedicatedButton", dedicatedButton),
            ("hostedButton", hostedButton),
            ("statusText", statusText),
            ("statusIndicator", indicator),
            ("messageText", message),
            ("versionText", version));

        return root;
    }

    private static (TextMeshProUGUI, Image) CreateStatusRow(Transform parent, TMP_FontAsset font, Sprite plainSprite)
    {
        GameObject row = CreateUiObject("StatusRow", parent);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        AddLayoutElement(row, 16f);

        Image indicator = CreateImage("StatusIndicator", row.transform, plainSprite, Color.white);
        indicator.raycastTarget = false;
        LayoutElement indicatorSize = indicator.gameObject.AddComponent<LayoutElement>();
        indicatorSize.minWidth = indicatorSize.preferredWidth = 7f;
        indicatorSize.minHeight = indicatorSize.preferredHeight = 7f;

        TextMeshProUGUI text = CreateText("StatusText", row.transform, "Server Status: Checking...", 10, font,
            Color.white, FontStyles.Normal, 0);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.richText = true;

        return (text, indicator);
    }

    private static Button CreateButton(string name, Transform parent, string label, Sprite sprite, TMP_FontAsset font)
    {
        Image image = CreateImage(name, parent, sprite, Color.white);
        AddLayoutElement(image.gameObject, 30f);

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = new ColorBlock
        {
            normalColor = new Color(0.88f, 0.88f, 0.88f, 1f),
            highlightedColor = Color.white,
            pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f),
            selectedColor = Color.white,
            disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };

        TextMeshProUGUI text = CreateText("Label", image.transform, label, 13, font, Color.white, FontStyles.Bold, 0);
        Stretch(text.rectTransform);

        return button;
    }

    private static void CreateDivider(Transform parent, Sprite sprite)
    {
        Image divider = CreateImage("Divider", parent, sprite, DividerColor);
        divider.raycastTarget = false;
        AddLayoutElement(divider.gameObject, 1f);
    }

    #endregion

    #region Helpers

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
        gameObject.layer = parent.gameObject.layer;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = CreateUiObject(name, parent).AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float size,
        TMP_FontAsset font, Color color, FontStyles style, float preferredHeight)
    {
        TextMeshProUGUI text = CreateUiObject(name, parent).AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
        }

        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        if (preferredHeight > 0f)
        {
            AddLayoutElement(text.gameObject, preferredHeight);
        }

        return text;
    }

    private static void AddVerticalLayout(GameObject target)
    {
        VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.spacing = 5f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = target.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static void AddLayoutElement(GameObject target, float height)
    {
        LayoutElement element = target.AddComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void PinToBottomRight(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-8f, 6f);
        rect.sizeDelta = new Vector2(120f, 12f);
        rect.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.BottomRight;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"ConnectionMenuBuilder: Sprite not found at {path}. Using a plain box instead.");
        }

        return sprite;
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == objectName)
                {
                    return transform.gameObject;
                }
            }
        }

        return null;
    }

    private static NetworkManager FindNetworkManager()
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            NetworkManager networkManager = root.GetComponentInChildren<NetworkManager>(true);
            if (networkManager != null)
            {
                return networkManager;
            }
        }

        return null;
    }

    private static void AssignReferences(Object target, params (string field, Object value)[] references)
    {
        SerializedObject serialized = new SerializedObject(target);
        foreach ((string field, Object value) in references)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogWarning($"ConnectionMenuBuilder: {target.GetType().Name} has no field '{field}'.", target);
                continue;
            }

            property.objectReferenceValue = value;
        }

        serialized.ApplyModifiedProperties();
    }

    #endregion
}
