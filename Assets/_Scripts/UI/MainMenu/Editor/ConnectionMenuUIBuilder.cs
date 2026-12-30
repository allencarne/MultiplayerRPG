using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor-only asset that rebuilds the Beach scene's connection menu from the UI kit and theme.
/// Open the Beach scene, then press "Rebuild Connection Menu UI" on this asset.
/// Only the visuals are rebuilt: the ConnectionMenu object, its scripts and service references stay.
/// The old visuals are moved, disabled, into a "Legacy UI" child, the rebuild is one Undo step,
/// and nothing is saved until you save the scene.
/// </summary>
/// <remarks>An Inspector button is used instead of a [MenuItem] because MenuItem needs a static method.</remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Connection Menu UI Builder")]
public class ConnectionMenuUIBuilder : ScriptableObject
{
    private const string DialogTitle = "Connection Menu UI Builder";
    private const string ContentName = "Menu Content";
    private const string LegacyRootName = "Legacy UI (old, disabled)";
    private const float WindowWidth = 224f;
    private const float WindowHeight = 148f;
    private const float ScreenMargin = 8f;
    private const float ButtonHeight = 18f;
    private const float HintHeight = 8f;

    [SerializeField] private UIThemeSettings themeSettings;

    private readonly string[] requiredKitPrefabs =
    {
        UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName, UIKitPrefabFactory.PanelInsetName,
        UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.DividerName, UIKitPrefabFactory.WindowName
    };

    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
    }

    public void Rebuild()
    {
        if (!CanBuild(out ConnectionMenu menu, out string problem))
        {
            Show(problem);
            return;
        }

        Transform root = menu.transform;
        Transform previous = root.Find(ContentName);
        if (previous != null && !EditorUtility.DisplayDialog(DialogTitle,
                $"'{ContentName}' already exists. Replace it with a fresh build?", "Rebuild", "Cancel"))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Rebuild Connection Menu UI");

        List<string> report = new List<string>();
        SerializedFieldWriter writer = new SerializedFieldWriter();
        CharacterSelectUIElements ui = new CharacterSelectUIElements(themeSettings, themeSettings.DefaultTheme, writer);
        UIPolishFactory polish = new UIPolishFactory(themeSettings, themeSettings.DefaultTheme, writer);

        ConnectionMenuParts parts = BuildContent(root, ui, polish);
        AddSelectionRestorer(parts, menu.gameObject.scene, writer, report);
        Undo.RegisterCreatedObjectUndo(parts.ContentAppear.gameObject, "Build Connection Menu UI");

        MoveOldUIToLegacy(root, parts.ContentAppear.transform, previous, ui, report);
        if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
        RemoveRootCanvasGroup(menu, report);
        WireMenu(menu, parts, writer);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Selection.activeGameObject = parts.ContentAppear.gameObject;

        report.Insert(0, $"Built '{ContentName}'. Save the scene (Ctrl+S) to keep it, or use Edit > Undo to go back.\n");
        Show(string.Join("\n", report));
    }

    public void DeleteLegacyUI()
    {
        if (!TryFindConnectionMenu(out ConnectionMenu menu, out string problem))
        {
            Show(problem);
            return;
        }

        Transform legacy = menu.transform.Find(LegacyRootName);
        if (legacy == null)
        {
            Show($"There is no '{LegacyRootName}' object under '{menu.name}'.");
            return;
        }

        List<string> references = new LegacyReferenceFinder().FindReferencesInto(legacy, menu.gameObject.scene);
        if (references.Count > 0)
        {
            Show("Not deleted. These still point into the old UI:\n\n" + string.Join("\n", references));
            return;
        }

        if (!EditorUtility.DisplayDialog(DialogTitle,
                $"Nothing references '{LegacyRootName}' any more. Delete it? You can Undo, and nothing is saved until you save the scene.",
                "Delete", "Cancel"))
        {
            return;
        }

        Undo.DestroyObjectImmediate(legacy.gameObject);
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
    }

    #region Build

    // Entrance, in order: the backdrop fades in, the window pops up, the rows pop in one by one,
    // and the version number fades in last.
    private ConnectionMenuParts BuildContent(Transform root, CharacterSelectUIElements ui, UIPolishFactory polish)
    {
        ConnectionMenuParts parts = new ConnectionMenuParts();
        GameObject content = ui.Empty(ContentName, root);
        ui.Stretch(content, 0f, 0f, 0f, 0f);
        parts.ContentAppear = polish.AddAppear(content, new UIAppearSettings { Duration = 0.2f, HideDuration = 0.18f });

        GameObject backdrop = ui.Empty("Backdrop", content.transform);
        ui.Stretch(backdrop, 0f, 0f, 0f, 0f);
        ui.AddPlainImage(backdrop, new Color(0f, 0f, 0f, 0.5f), true); // Dims the beach and blocks clicks into the world.

        BuildWindow(content.transform, ui, polish, parts);
        BuildRows(ui, parts);
        BuildVersion(content.transform, ui, polish, parts);
        return parts;
    }

    private void BuildWindow(Transform parent, CharacterSelectUIElements ui, UIPolishFactory polish, ConnectionMenuParts parts)
    {
        GameObject window = ui.Kit(UIKitPrefabFactory.WindowName, parent, "Window");
        parts.Window = ui.Place(window, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
        polish.AddAppear(window, new UIAppearSettings
        {
            Delay = 0.03f, Duration = 0.35f, Fade = false, FromOffset = new Vector2(0f, -8f), FromScale = 0.92f
        });

        ui.SetText(window.transform.Find("HeaderBar/Title").gameObject, "Choose Your World", TextAlignmentOptions.MidlineLeft);

        // There is nothing behind this menu to go back to, so it can't be closed.
        GameObject close = window.transform.Find("CloseButton").gameObject;
        close.SetActive(false);
        ui.Record(close);

        parts.Body = window.transform.Find("Content");
        AddColumnLayout(parts.Body.gameObject);
        polish.AddStagger(parts.Body.gameObject, 0.2f, 0.04f);
    }

    private void BuildRows(CharacterSelectUIElements ui, ConnectionMenuParts parts)
    {
        Transform body = parts.Body;
        AddText(ui, body, UIKitPrefabFactory.TextSmallName, "Subtitle", "How do you want to play?", 10f);
        BuildStatusRow(body, ui, parts);
        AddRowHeight(ui.Kit(UIKitPrefabFactory.DividerName, body, "Divider"), 1f);

        parts.DedicatedButton = BuildButton(ui, body, "Dedicated Button", "Join Server");
        AddText(ui, body, UIKitPrefabFactory.TextSmallName, "Dedicated Hint", "The always-on world", HintHeight);
        parts.HostedButton = BuildButton(ui, body, "Hosted Button", "Host / Join Test Game");
        AddText(ui, body, UIKitPrefabFactory.TextSmallName, "Hosted Hint", "First player hosts, others join", HintHeight);

        parts.MessageText = AddText(ui, body, UIKitPrefabFactory.TextSmallName, "Message", string.Empty, 16f);
        parts.MessageText.textWrappingMode = TextWrappingModes.Normal;
        // ConnectionMenu colours the message (normal or error), so the theme must not overwrite it.
        ui.ThemeText(parts.MessageText, UITextStyleRole.Small, UITextColorRole.Secondary, false);
    }

    private void BuildStatusRow(Transform parent, CharacterSelectUIElements ui, ConnectionMenuParts parts)
    {
        GameObject row = ui.Kit(UIKitPrefabFactory.PanelInsetName, parent, "Status Row");
        row.GetComponent<Image>().raycastTarget = false;
        AddRowHeight(row, 16f);

        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(6, 6, 0, 0);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        GameObject indicator = ui.Empty("Status Indicator", row.transform);
        parts.StatusIndicator = ui.AddPlainImage(indicator, Color.white, false);
        LayoutElement dot = indicator.AddComponent<LayoutElement>();
        dot.minWidth = dot.preferredWidth = 4f;
        dot.minHeight = dot.preferredHeight = 4f;

        GameObject status = ui.KitText(UIKitPrefabFactory.TextName, row.transform, "Status Text",
            "Server Status: Checking...", TextAlignmentOptions.MidlineLeft);
        parts.StatusText = status.GetComponent<TextMeshProUGUI>();
        parts.StatusText.richText = true;
        parts.StatusText.textWrappingMode = TextWrappingModes.NoWrap;
        ui.Record(parts.StatusText);
    }

    private void BuildVersion(Transform parent, CharacterSelectUIElements ui, UIPolishFactory polish, ConnectionMenuParts parts)
    {
        GameObject version = ui.KitText(UIKitPrefabFactory.TextSmallName, parent, "Version", "v" + Application.version,
            TextAlignmentOptions.BottomRight);
        ui.Place(version, new Vector2(1f, 0f), new Vector2(-6f, 4f), new Vector2(120f, 10f));
        polish.AddAppear(version, new UIAppearSettings { Delay = 0.4f, Duration = 0.4f });
        parts.VersionText = version.GetComponent<TextMeshProUGUI>();
    }

    private Button BuildButton(CharacterSelectUIElements ui, Transform parent, string objectName, string label)
    {
        GameObject button = ui.Kit(UIKitPrefabFactory.ButtonName, parent, objectName);
        AddRowHeight(button, ButtonHeight);
        ui.SetButtonLabel(button, label);
        return button.GetComponent<Button>();
    }

    private TextMeshProUGUI AddText(CharacterSelectUIElements ui, Transform parent, string prefabName, string objectName,
        string value, float height)
    {
        GameObject text = ui.KitText(prefabName, parent, objectName, value, TextAlignmentOptions.Center);
        AddRowHeight(text, height);
        return text.GetComponent<TextMeshProUGUI>();
    }

    private void AddColumnLayout(GameObject target)
    {
        VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 3, 3);
        layout.spacing = 3f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    private void AddRowHeight(GameObject target, float height)
    {
        LayoutElement element = target.AddComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
    }

    #endregion

    #region Wiring

    // Waits for controller input before selecting, so mouse users don't see a button light up on its own.
    // Dedicated is first, but it's skipped while the server is offline or still being checked.
    private void AddSelectionRestorer(ConnectionMenuParts parts, Scene scene, SerializedFieldWriter writer, List<string> report)
    {
        InputSystemUIInputModule inputModule = FindInputModule(scene);
        if (inputModule == null)
        {
            report.Add("No InputSystemUIInputModule found: skipped the selection restorer for controllers.");
            return;
        }

        UISelectionRestorer restorer = parts.ContentAppear.gameObject.AddComponent<UISelectionRestorer>();
        SerializedObject fields = new SerializedObject(restorer);
        writer.SetObject(fields, "inputModule", inputModule);
        writer.SetObjectArray(fields, "fallbacks", new Object[] { parts.DedicatedButton, parts.HostedButton });
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    // Leaves connectionManager and statusMonitor as they are: those were set up by the network builder.
    private void WireMenu(ConnectionMenu menu, ConnectionMenuParts parts, SerializedFieldWriter writer)
    {
        SerializedObject fields = new SerializedObject(menu);
        writer.SetObject(fields, "themeSettings", themeSettings);
        writer.SetObject(fields, "contentAppear", parts.ContentAppear);
        writer.SetObject(fields, "panel", parts.Window);
        writer.SetFloat(fields, "maxPanelWidth", WindowWidth);
        writer.SetFloat(fields, "screenMargin", ScreenMargin);
        writer.SetObject(fields, "dedicatedButton", parts.DedicatedButton);
        writer.SetObject(fields, "hostedButton", parts.HostedButton);
        writer.SetObject(fields, "statusText", parts.StatusText);
        writer.SetObject(fields, "statusIndicator", parts.StatusIndicator);
        writer.SetObject(fields, "messageText", parts.MessageText);
        writer.SetObject(fields, "versionText", parts.VersionText);
        fields.ApplyModifiedProperties(); // With Undo, so Edit > Undo restores the old wiring too.
    }

    // ConnectionMenu now shows and hides Menu Content instead of fading its root, so this is unused.
    private void RemoveRootCanvasGroup(ConnectionMenu menu, List<string> report)
    {
        if (!menu.TryGetComponent(out CanvasGroup group)) return;
        Undo.DestroyObjectImmediate(group);
        report.Add("Removed the unused CanvasGroup from the ConnectionMenu object.");
    }

    private void MoveOldUIToLegacy(Transform root, Transform newContent, Transform previous, CharacterSelectUIElements ui,
        List<string> report)
    {
        Transform legacy = root.Find(LegacyRootName);
        List<Transform> oldUI = new List<Transform>();
        foreach (Transform child in root)
        {
            if (child != newContent && child != legacy && child != previous) oldUI.Add(child);
        }
        if (oldUI.Count == 0) return;

        if (legacy == null) legacy = CreateLegacyRoot(root, ui);
        foreach (Transform child in oldUI)
        {
            Undo.SetTransformParent(child, legacy, false, "Move old Connection Menu UI");
        }
        report.Add($"Moved {oldUI.Count} old UI objects into '{LegacyRootName}'. It is disabled, so none of it runs.");
        report.Add("When you're happy with the new UI, press 'Delete Legacy UI' on this asset.");
    }

    private Transform CreateLegacyRoot(Transform root, CharacterSelectUIElements ui)
    {
        GameObject legacy = ui.Empty(LegacyRootName, root);
        ui.Stretch(legacy, 0f, 0f, 0f, 0f);
        legacy.transform.SetAsFirstSibling();
        legacy.SetActive(false);
        Undo.RegisterCreatedObjectUndo(legacy, "Create Legacy UI");
        return legacy.transform;
    }

    #endregion

    #region Checks

    private bool CanBuild(out ConnectionMenu menu, out string problem)
    {
        menu = null;
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (themeSettings == null || themeSettings.DefaultTheme == null)
            problem = "Assign SO_UIThemeSettings (with a Default Theme) to this builder.";
        else if (FindMissingKitPrefab() is string missing)
            problem = $"The UI kit prefab '{missing}' is missing. Run 'Build UI Kit' on the UI Kit Builder first.";
        else TryFindConnectionMenu(out menu, out problem);
        return problem == null;
    }

    private string FindMissingKitPrefab()
    {
        foreach (string prefabName in requiredKitPrefabs)
        {
            string path = CharacterSelectUIElements.KitFolder + "/" + prefabName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return prefabName;
        }
        return null;
    }

    private bool TryFindConnectionMenu(out ConnectionMenu menu, out string problem)
    {
        menu = null;
        problem = null;
        int found = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ConnectionMenu candidate in root.GetComponentsInChildren<ConnectionMenu>(true))
                {
                    menu = candidate;
                    found++;
                }
            }
        }

        if (found == 0) problem = "Open the Beach scene first (it has the ConnectionMenu).";
        else if (found > 1) problem = "More than one ConnectionMenu is open. Close the other scenes first.";
        return problem == null;
    }

    private InputSystemUIInputModule FindInputModule(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            EventSystem eventSystem = root.GetComponentInChildren<EventSystem>(true);
            if (eventSystem != null && eventSystem.TryGetComponent(out InputSystemUIInputModule module)) return module;
        }
        return null;
    }

    private void Show(string message) => EditorUtility.DisplayDialog(DialogTitle, message, "OK");

    #endregion
}
