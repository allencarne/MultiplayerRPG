using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// ONE-TIME tool: builds the new skill bar parts (cooldown sweep, tints, flash, key labels) into both
/// skill bars on Prefab_Player and wires SkillBarUI to them. Delete this folder and the tool asset
/// once the bars are checked in Play Mode.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/Tools/Skill Bar Tool (one-time)")]
public class SkillBarTool : ScriptableObject
{
    public const string DialogTitle = "Skill Bar Tool";
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string RichTextThemePath = "Assets/ScriptableObjects/Misc/SO_RichTextTheme.asset";
    private const string ActionsPath = "Assets/Settings/PlayerControls.inputactions";
    private const string GlyphFolder = "Assets/ScriptableObjects/UI/Input";
    private const string GlyphSetPath = GlyphFolder + "/SO_InputGlyphSet.asset";
    private const string GlyphSpritesPath = "Assets/Art/UI/Input Glyphs/all input icons same size.asset";
    private const string PlayerMapName = "Player";

    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private UIThemeSettings themeSettings;
    [Tooltip("Optional. Its Recharge colour becomes the alacrity colour of the cooldown numbers.")]
    [SerializeField] private RichTextTheme richTextTheme;
    [SerializeField] private SkillBarBuildSettings settings = new SkillBarBuildSettings();
    [SerializeField, TextArea(4, 20)] private string lastReport;

    public string LastReport => lastReport;

    private void Reset() => FillDefaults();

    public void Build()
    {
        FillDefaults();
        string problem = FindProblem();
        if (problem != null)
        {
            EditorUtility.DisplayDialog(DialogTitle, problem, "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog(DialogTitle,
            "This edits Prefab_Player: both skill bars get new parts, and the old Black overlays move to a disabled " +
            "Legacy child. On a bar built before, it only restyles the desktop bar. Commit first so you can undo it.",
            "Build", "Cancel")) return;

        List<string> report = new List<string>();
        InputGlyphSet glyphs = LoadOrCreateGlyphSet(report);
        BuildPrefab(glyphs, report);
        AssetDatabase.SaveAssets();
        lastReport = string.Join("\n", report);
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(DialogTitle, lastReport, "OK");
    }

    private void BuildPrefab(InputGlyphSet glyphs, List<string> report)
    {
        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements elements = new UIKitElements(themeSettings, themeSettings.DefaultTheme, writer);
        UIPolishFactory polish = new UIPolishFactory(themeSettings, themeSettings.DefaultTheme, writer);
        SkillSlotBuilder slots = new SkillSlotBuilder(elements, polish, writer, glyphs, LoadActions(), settings, report);
        Color? boosted = richTextTheme != null ? richTextTheme.Recharge : (Color?)null;
        SkillBarBuilder bars = new SkillBarBuilder(slots, writer, boosted, settings.SlotSpacing, report);

        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bars.Build(root);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Saved {playerPrefab.name}." : $"FAILED to save {playerPrefab.name}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void FillDefaults()
    {
        if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (themeSettings == null) themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (richTextTheme == null) richTextTheme = AssetDatabase.LoadAssetAtPath<RichTextTheme>(RichTextThemePath);
    }

    private string FindProblem()
    {
        if (playerPrefab == null) return "Assign Player Prefab (Prefab_Player).";
        if (themeSettings == null || themeSettings.DefaultTheme == null) return "Assign the Theme Settings asset (SO_UIThemeSettings) with a default theme.";
        if (AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(GlyphSpritesPath) == null) return $"The glyph sprite asset is missing: {GlyphSpritesPath}";
        string missingKit = new UIKitElements(themeSettings, themeSettings.DefaultTheme, new SerializedFieldWriter())
            .FindMissingKitPrefab(SkillSlotBuilder.TextPrefab, SkillSlotBuilder.SmallTextPrefab);
        return missingKit != null ? $"The kit prefab {missingKit} is missing. Build the UI kit first." : null;
    }

    private InputGlyphSet LoadOrCreateGlyphSet(List<string> report)
    {
        InputGlyphSet glyphs = AssetDatabase.LoadAssetAtPath<InputGlyphSet>(GlyphSetPath);
        if (glyphs == null)
        {
            if (!AssetDatabase.IsValidFolder(GlyphFolder)) AssetDatabase.CreateFolder("Assets/ScriptableObjects/UI", "Input");
            glyphs = CreateInstance<InputGlyphSet>();
            AssetDatabase.CreateAsset(glyphs, GlyphSetPath);
            report.Add($"Created {GlyphSetPath}.");
        }

        SerializedObject fields = new SerializedObject(glyphs);
        if (fields.FindProperty("spriteAsset").objectReferenceValue == null)
        {
            new SerializedFieldWriter().SetObject(fields, "spriteAsset", AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(GlyphSpritesPath));
            fields.ApplyModifiedPropertiesWithoutUndo();
            report.Add("Gave the glyph set the copied input icon sprites.");
        }
        return glyphs;
    }

    // The .inputactions importer makes one InputActionReference sub-asset per action.
    private Dictionary<string, InputActionReference> LoadActions()
    {
        Dictionary<string, InputActionReference> actions = new Dictionary<string, InputActionReference>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ActionsPath))
        {
            if (!(asset is InputActionReference reference) || reference.action == null) continue;
            if (reference.action.actionMap == null || reference.action.actionMap.name != PlayerMapName) continue;
            actions[reference.action.name] = reference;
        }
        return actions;
    }
}
