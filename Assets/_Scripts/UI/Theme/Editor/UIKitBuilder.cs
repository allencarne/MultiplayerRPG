using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Editor-only asset that builds the UI theme assets, the UI kit prefabs and a sandbox scene.
/// Create one with Create > Scriptable Objects > UI > UI Kit Builder, then press "Build UI Kit".
/// It never overwrites: anything that already exists is kept, so it is safe to run again
/// after deleting a single prefab you want rebuilt.
/// </summary>
/// <remarks>
/// An asset with an Inspector button is used instead of a [MenuItem], because MenuItem needs a
/// static method and this project avoids new statics.
/// </remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/UI Kit Builder")]
public class UIKitBuilder : ScriptableObject
{
    private const string DialogTitle = "UI Kit Builder";

    [Header("Content for the Default theme")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite panelInsetSprite;
    [SerializeField] private Sprite slotSprite;
    [SerializeField] private Sprite headerBarSprite;
    [SerializeField] private Sprite dividerSprite;
    [SerializeField] private Sprite buttonSprite;

    public TMP_FontAsset Font => font;
    public Sprite PanelSprite => panelSprite;
    public Sprite PanelInsetSprite => panelInsetSprite;
    public Sprite SlotSprite => slotSprite;
    public Sprite HeaderBarSprite => headerBarSprite;
    public Sprite DividerSprite => dividerSprite;
    public Sprite ButtonSprite => buttonSprite;

    // Called by Unity when the asset is created: start from the sprites the connection menu already uses.
    private void Reset()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/Font_Retro Gaming SDF.asset");
        panelSprite = LoadSprite("Spr_9Slice_Brown.png");
        panelInsetSprite = LoadSprite("Spr_9Slice_Brown.png");
        slotSprite = LoadSprite("9Slice_Black_Transparent.png");
        headerBarSprite = LoadSprite("Spr_9Slice_Brown.png");
        dividerSprite = LoadSprite("9Slice_White.png");
        buttonSprite = LoadSprite("Spr_9Slice_LimeGreen_Dark.png");
    }

    public void BuildKit()
    {
        if (!CanBuild(out string problem))
        {
            EditorUtility.DisplayDialog(DialogTitle, problem, "OK");
            return;
        }

        List<string> report = new List<string>();
        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitThemeAssetFactory themeFactory = new UIKitThemeAssetFactory(this, writer, report);
        UIThemeSettings settings = themeFactory.Build(out UITheme defaultTheme);

        BuildPrefabsAndSandbox(defaultTheme, settings, writer, report);

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(DialogTitle, string.Join("\n", report), "OK");
    }

    public void AddThemeLoaderToActiveScene()
    {
        UIThemeSettings settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (settings == null)
        {
            EditorUtility.DisplayDialog(DialogTitle, "Build the UI kit first. It creates the theme settings asset.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (SceneHasThemeLoader(scene))
        {
            EditorUtility.DisplayDialog(DialogTitle, $"'{scene.name}' already has a UIThemeLoader.", "OK");
            return;
        }

        GameObject loader = new GameObject("UIThemeLoader");
        Undo.RegisterCreatedObjectUndo(loader, "Add UI Theme Loader");
        UIThemeLoader component = loader.AddComponent<UIThemeLoader>();
        SerializedObject serialized = new SerializedObject(component);
        new SerializedFieldWriter().SetObject(serialized, "themeSettings", settings);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = loader;
    }

    // Prefabs are built in a temporary additive scene so the scene you have open is never touched.
    private void BuildPrefabsAndSandbox(UITheme theme, UIThemeSettings settings, SerializedFieldWriter writer,
        List<string> report)
    {
        Scene previousActive = SceneManager.GetActiveScene();
        Scene workScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(workScene);

        try
        {
            UIKitPrefabFactory prefabs = new UIKitPrefabFactory(theme, settings, writer, report);
            prefabs.Build(workScene);

            UIKitSandboxFactory sandbox = new UIKitSandboxFactory(settings, prefabs, writer, report);
            sandbox.BuildIfMissing(workScene);
        }
        finally
        {
            SceneManager.SetActiveScene(previousActive);
            EditorSceneManager.CloseScene(workScene, true);
        }
    }

    private bool CanBuild(out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            problem = "Exit Play Mode first.";
        }
        else if (font == null || panelSprite == null || buttonSprite == null)
        {
            problem = "Assign at least the Font, Panel Sprite and Button Sprite on this builder.";
        }
        else if (HasUntitledScene())
        {
            problem = "Save your open scene first. Unity can't add the temporary build scene next to an untitled one.";
        }
        return problem == null;
    }

    private bool HasUntitledScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) return true;
        }
        return false;
    }

    private bool SceneHasThemeLoader(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<UIThemeLoader>(true) != null) return true;
        }
        return false;
    }

    private Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Misc/9Slice/" + fileName);
    }
}
