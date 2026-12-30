using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor-only asset that rebuilds the CharacterSelect scene's UI from the UI kit and theme.
/// Open the CharacterSelect scene, then press "Rebuild Character Select UI" on this asset.
/// The old UI is moved, disabled, into a "Legacy UI" object rather than deleted, the whole rebuild
/// is one Undo step, and nothing is saved until you save the scene.
/// </summary>
/// <remarks>An Inspector button is used instead of a [MenuItem] because MenuItem needs a static method.</remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Character Select UI Builder")]
public class CharacterSelectUIBuilder : ScriptableObject
{
    private const string DialogTitle = "Character Select UI Builder";
    private const string NewRootName = "CharacterSelect UI";
    private const string LegacyRootName = "Legacy UI (old, disabled)";
    private const float SlotSpacing = 166f;

    [SerializeField] private UIThemeSettings themeSettings;

    private readonly string[] requiredKitPrefabs =
    {
        UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName, UIKitPrefabFactory.TextHeaderName,
        UIKitPrefabFactory.TextTitleName, UIKitPrefabFactory.PanelName, UIKitPrefabFactory.PanelInsetName,
        UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.DividerName, UIKitPrefabFactory.WindowName
    };

    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
    }

    public void Rebuild()
    {
        if (!CanBuild(out CharacterSelect select, out string problem) || !TryReadSources(select, out CharacterSelectSources sources))
        {
            if (problem != null) Show(problem);
            return;
        }

        Transform canvas = select.transform;
        Transform previous = canvas.Find(NewRootName);
        if (previous != null && !EditorUtility.DisplayDialog(DialogTitle,
                $"'{NewRootName}' already exists. Replace it with a fresh build?", "Rebuild", "Cancel"))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Rebuild Character Select UI");

        List<string> report = new List<string>();
        SerializedFieldWriter writer = new SerializedFieldWriter();
        CharacterSelectUIElements ui = new CharacterSelectUIElements(themeSettings, themeSettings.DefaultTheme, writer);

        GameObject root = BuildAndWire(canvas, sources, ui, writer, report);
        MoveOldUIToLegacy(canvas, root.transform, previous, ui, report);
        if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
        MatchCanvasToHeight(canvas, report);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(select.gameObject.scene);
        Selection.activeGameObject = root;

        report.Insert(0, $"Built '{NewRootName}'. Save the scene (Ctrl+S) to keep it, or use Edit > Undo to go back.\n");
        Show(string.Join("\n", report));
    }

    public void DeleteLegacyUI()
    {
        if (!TryFindCharacterSelect(out CharacterSelect select, out string problem))
        {
            Show(problem);
            return;
        }

        Transform legacy = select.transform.Find(LegacyRootName);
        if (legacy == null)
        {
            Show($"There is no '{LegacyRootName}' object under '{select.name}'.");
            return;
        }

        List<string> references = new LegacyReferenceFinder().FindReferencesInto(legacy, select.gameObject.scene);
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
        EditorSceneManager.MarkSceneDirty(select.gameObject.scene);
    }

    private GameObject BuildAndWire(Transform canvas, CharacterSelectSources sources, CharacterSelectUIElements ui,
        SerializedFieldWriter writer, List<string> report)
    {
        CharacterFigureCopier figures = new CharacterFigureCopier(ui);
        CharacterSlotCardBuilder cards = new CharacterSlotCardBuilder(ui, figures, writer);
        CharacterCreatorPanelBuilder creatorBuilder = new CharacterCreatorPanelBuilder(ui,
            new OptionsColumnBuilder(ui), new ThemedInputFieldBuilder(ui), figures);
        CharacterSelectUIWiring wiring = new CharacterSelectUIWiring(writer, report);

        GameObject root = ui.Empty(NewRootName, canvas);
        ui.Stretch(root, 0f, 0f, 0f, 0f);
        BuildHeadings(root.transform, ui);
        CharacterSlotCardParts[] slots = BuildSlots(root.transform, sources, ui, cards);
        CharacterCreatorPanelParts panel = creatorBuilder.Build(root.transform, sources);

        CharacterCreator creator = wiring.AddCreatorComponents(panel, sources, out _);
        for (int i = 0; i < slots.Length; i++) wiring.AddSlotListeners(sources.Select, slots[i], i + 1);
        wiring.AddCreatorListeners(creator, panel, slots, FindEventSystem(canvas.gameObject.scene));
        panel.Root.SetActive(false); // CharacterSelect opens it when there are no characters or an empty slot is picked.

        Undo.RegisterCreatedObjectUndo(root, "Build Character Select UI");
        wiring.WireCharacterSelect(sources.Select, creator, panel.Root, slots);
        return root;
    }

    private void BuildHeadings(Transform root, CharacterSelectUIElements ui)
    {
        GameObject title = ui.KitText(UIKitPrefabFactory.TextTitleName, root, "Title", "Choose Your Character",
            TextAlignmentOptions.Center);
        ui.Place(title, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(320f, 20f));

        GameObject hint = ui.KitText(UIKitPrefabFactory.TextSmallName, root, "Hint",
            "Pick a character to play, or an empty slot to create one.", TextAlignmentOptions.Center);
        ui.Place(hint, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(420f, 10f));
    }

    private CharacterSlotCardParts[] BuildSlots(Transform root, CharacterSelectSources sources,
        CharacterSelectUIElements ui, CharacterSlotCardBuilder cards)
    {
        GameObject slotsRoot = ui.Empty("Slots", root);
        float width = SlotSpacing * (CharacterSelectSources.SlotCount - 1) + CharacterSlotCardBuilder.CardWidth;
        ui.Place(slotsRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(width, CharacterSlotCardBuilder.CardHeight));

        CharacterSlotCardParts[] slots = new CharacterSlotCardParts[CharacterSelectSources.SlotCount];
        float firstX = -SlotSpacing * (slots.Length - 1) * 0.5f;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = cards.Build(slotsRoot.transform, i + 1, firstX + SlotSpacing * i, sources.SlotFigure(i));
        }
        return slots;
    }

    private void MoveOldUIToLegacy(Transform canvas, Transform newRoot, Transform previous, CharacterSelectUIElements ui,
        List<string> report)
    {
        Transform legacy = canvas.Find(LegacyRootName);
        List<Transform> oldUI = new List<Transform>();
        foreach (Transform child in canvas)
        {
            if (child != newRoot && child != legacy && child != previous) oldUI.Add(child);
        }
        if (oldUI.Count == 0) return;

        if (legacy == null) legacy = CreateLegacyRoot(canvas, ui);
        foreach (Transform child in oldUI)
        {
            Undo.SetTransformParent(child, legacy, false, "Move old Character Select UI");
        }
        report.Add($"Moved {oldUI.Count} old UI objects into '{LegacyRootName}'. It is disabled, so none of it runs.");
        report.Add("When you're happy with the new UI, press 'Delete Legacy UI' on this asset.");
    }

    private Transform CreateLegacyRoot(Transform canvas, CharacterSelectUIElements ui)
    {
        GameObject legacy = ui.Empty(LegacyRootName, canvas);
        ui.Stretch(legacy, 0f, 0f, 0f, 0f);
        legacy.transform.SetAsFirstSibling();
        legacy.SetActive(false);
        Undo.RegisterCreatedObjectUndo(legacy, "Create Legacy UI");
        return legacy.transform;
    }

    // Match height = 1 keeps the UI the same size on wider screens, like the other canvases built with the kit.
    private void MatchCanvasToHeight(Transform canvas, List<string> report)
    {
        if (!canvas.TryGetComponent(out CanvasScaler scaler) || Mathf.Approximately(scaler.matchWidthOrHeight, 1f)) return;
        Undo.RecordObject(scaler, "Match Canvas To Height");
        scaler.matchWidthOrHeight = 1f;
        report.Add("Canvas Scaler: Match set to 1 (height), like the other kit canvases.");
    }

    private bool CanBuild(out CharacterSelect select, out string problem)
    {
        select = null;
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (themeSettings == null || themeSettings.DefaultTheme == null)
            problem = "Assign SO_UIThemeSettings (with a Default Theme) to this builder.";
        else if (FindMissingKitPrefab() is string missing)
            problem = $"The UI kit prefab '{missing}' is missing. Run 'Build UI Kit' on the UI Kit Builder first.";
        else if (!TryFindCharacterSelect(out select, out problem)) return false;
        else if (!select.TryGetComponent(out Canvas _))
            problem = $"'{select.name}' has a CharacterSelect but no Canvas. This tool expects CharacterSelect on the Canvas.";
        return problem == null;
    }

    private bool TryReadSources(CharacterSelect select, out CharacterSelectSources sources)
    {
        sources = new CharacterSelectSources();
        if (sources.TryRead(select, out string problem)) return true;
        Show(problem);
        return false;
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

    private bool TryFindCharacterSelect(out CharacterSelect select, out string problem)
    {
        select = null;
        problem = null;
        int found = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (CharacterSelect candidate in root.GetComponentsInChildren<CharacterSelect>(true))
                {
                    select = candidate;
                    found++;
                }
            }
        }

        if (found == 0) problem = "Open the CharacterSelect scene first.";
        else if (found > 1) problem = "More than one CharacterSelect is open. Close the other scenes first.";
        return problem == null;
    }

    private EventSystem FindEventSystem(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            EventSystem eventSystem = root.GetComponentInChildren<EventSystem>(true);
            if (eventSystem != null) return eventSystem;
        }
        return null;
    }

    private void Show(string message) => EditorUtility.DisplayDialog(DialogTitle, message, "OK");
}
