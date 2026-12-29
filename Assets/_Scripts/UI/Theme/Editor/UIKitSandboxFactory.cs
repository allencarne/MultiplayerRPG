using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Creates Assets/Scenes/UIKit_Sandbox.unity: a camera and canvas set up like the player HUD,
/// an EventSystem for the new Input System, a UIThemeLoader, and one of each kit prefab.
/// </summary>
public class UIKitSandboxFactory
{
    private const string ScenePath = "Assets/Scenes/UIKit_Sandbox.unity";

    // Same as the PlayerUI canvas in Prefab_Player and the Beach camera.
    private const float ReferenceWidth = 640f;
    private const float ReferenceHeight = 360f;
    private const float ReferencePixelsPerUnit = 16f;
    private const float CameraOrthographicSize = 11.25f;
    private const string DefaultInputActionsPath =
        "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions";

    private readonly UIThemeSettings settings;
    private readonly UIKitPrefabFactory prefabs;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public UIKitSandboxFactory(UIThemeSettings settings, UIKitPrefabFactory prefabs, SerializedFieldWriter writer,
        List<string> report)
    {
        this.settings = settings;
        this.prefabs = prefabs;
        this.writer = writer;
        this.report = report;
    }

    public void BuildIfMissing(Scene scene)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            report.Add("Kept existing " + ScenePath);
            return;
        }

        Camera camera = CreateCamera();
        CreateEventSystem();
        CreateThemeLoader();
        Transform canvas = CreateCanvas(camera);
        PlaceWindowSample(canvas);
        PlaceStyleSamples(canvas);

        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        report.Add(saved ? "Created " + ScenePath : "FAILED to save " + ScenePath);
    }

    private Camera CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = CameraOrthographicSize;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.12f, 0.15f);
        return camera;
    }

    private void CreateEventSystem()
    {
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        InputSystemUIInputModule module = eventSystem.AddComponent<InputSystemUIInputModule>();

        // Reference the package's shared asset, like Beach and CharacterSelect do.
        // AssignDefaultActions() would embed a private copy of the actions in the scene instead.
        InputActionAsset defaultActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(DefaultInputActionsPath);
        if (defaultActions == null)
        {
            report.Add("Sandbox: couldn't find DefaultInputActions; set the EventSystem's Actions Asset by hand.");
            return;
        }
        module.actionsAsset = defaultActions;
    }

    private void CreateThemeLoader()
    {
        GameObject loader = new GameObject("UIThemeLoader");
        UIThemeLoader component = loader.AddComponent<UIThemeLoader>();
        SerializedObject serialized = new SerializedObject(component);
        writer.SetObject(serialized, "themeSettings", settings);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private Transform CreateCanvas(Camera camera)
    {
        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = LayerMask.NameToLayer("UI");

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 10f;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        scaler.referencePixelsPerUnit = ReferencePixelsPerUnit;
        return canvasObject.transform;
    }

    private void PlaceWindowSample(Transform canvas)
    {
        GameObject window = Place(UIKitPrefabFactory.WindowName, canvas, new Vector2(-120f, 0f));
        Transform content = window.transform.Find("Content");
        if (content == null) content = window.transform;

        GameObject body = Place(UIKitPrefabFactory.TextName, content, new Vector2(0f, 40f));
        SetSize(body, new Vector2(180f, 24f));
        SetText(body, "Every piece here comes from the UI kit.");

        GameObject divider = Place(UIKitPrefabFactory.DividerName, content, new Vector2(0f, 24f));
        SetSize(divider, new Vector2(180f, 1f));

        for (int i = 0; i < 4; i++)
        {
            Place(UIKitPrefabFactory.SlotName, content, new Vector2(-30f + i * 20f, 2f));
        }

        Place(UIKitPrefabFactory.ButtonName, content, new Vector2(0f, -36f));
    }

    private void PlaceStyleSamples(Transform canvas)
    {
        Place(UIKitPrefabFactory.TextTitleName, canvas, new Vector2(150f, 110f));
        Place(UIKitPrefabFactory.TextHeaderName, canvas, new Vector2(150f, 90f));
        Place(UIKitPrefabFactory.TextName, canvas, new Vector2(150f, 74f));
        Place(UIKitPrefabFactory.TextSmallName, canvas, new Vector2(150f, 62f));
        Place(UIKitPrefabFactory.PanelInsetName, canvas, new Vector2(150f, 10f));
        Place(UIKitPrefabFactory.PanelName, canvas, new Vector2(150f, -90f));
    }

    private GameObject Place(string prefabName, Transform parent, Vector2 position)
    {
        GameObject prefab = prefabs.Load(prefabName);
        if (prefab == null)
        {
            report.Add("Sandbox: missing prefab " + prefabName);
            return new GameObject(prefabName + " (missing)", typeof(RectTransform));
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        RectTransform rect = (RectTransform)instance.transform;
        rect.anchoredPosition = position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
        return instance;
    }

    private void SetSize(GameObject target, Vector2 size)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.sizeDelta = size;
        PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
    }

    private void SetText(GameObject target, string value)
    {
        TMP_Text text = target.GetComponent<TMP_Text>();
        if (text == null) return;
        text.text = value;
        PrefabUtility.RecordPrefabInstancePropertyModifications(text);
    }
}
