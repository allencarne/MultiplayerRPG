using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Attribute migration. Builds Prefab_UI_StatRow from kit pieces:
/// icon, name, value, and a -/+ group that shows only while there are points to spend.
/// </summary>
/// <remarks>
/// Built in a preview scene, so the open scene isn't touched. The row's definition, panel and
/// tooltip are set on each copy in the player prefab, not here.
/// Layout, in UI pixels: 158x10. Icon 8x8, name from x 11 (46 wide), value right-aligned from x 58,
/// -/+ group 32 wide on the right.
/// </remarks>
public class StatRowPrefabBuilder
{
    public const string Folder = "Assets/Prefabs/UI/Attributes";
    public const string PrefabPath = Folder + "/Prefab_UI_StatRow.prefab";
    public const float RowWidth = 158f;
    public const float RowHeight = 10f;

    private const float AllocationWidth = 32f;
    private const float ButtonSize = 9f;

    private readonly UIKitElements ui;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public StatRowPrefabBuilder(UIKitElements ui, UIPolishFactory polish, SerializedFieldWriter writer, List<string> report)
    {
        this.ui = ui;
        this.polish = polish;
        this.writer = writer;
        this.report = report;
    }

    public GameObject LoadOrBuild()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
        {
            report.Add($"Kept the existing {PrefabPath}.");
            return existing;
        }

        EnsureFolder();
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject row = BuildRow(scene);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(row, PrefabPath, out bool saved);
            report.Add(saved ? $"Created {PrefabPath}." : $"FAILED to save {PrefabPath}.");
            return saved ? prefab : null;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private GameObject BuildRow(Scene scene)
    {
        GameObject row = new GameObject("Stat Row", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(row, scene); // Before adding children, so the open scene is never touched.
        row.layer = LayerMask.NameToLayer("UI");
        ((RectTransform)row.transform).sizeDelta = new Vector2(RowWidth, RowHeight);

        // An invisible image, so the whole row (not only its text) takes the hover.
        Image hitArea = row.AddComponent<Image>();
        hitArea.color = Color.clear;
        Selectable selectable = row.AddComponent<Selectable>();
        selectable.transition = Selectable.Transition.None;

        Image icon = ui.Empty("Icon", row.transform).AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        ui.PlaceMiddleLeft(icon, 1f, 8f, 8f);

        TMP_Text nameText = ui.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Name", "Stat",
            UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.MidlineLeft);
        ui.ThemeText(nameText, UITextStyleRole.Small, UITextColorRole.Primary, false); // The stat's colour, set by the row.
        ui.Place(nameText, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(11f, 0f), new Vector2(46f, RowHeight));

        TMP_Text valueText = ui.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Value", "0",
            UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.MidlineRight);
        ui.Stretch(valueText, 58f, 1f, 0f, 0f);

        BuildAllocation(row.transform, out RectTransform group, out Button minus, out Button plus, out TMP_Text pending);
        AddFeedback(row, valueText);
        WireRow(row.AddComponent<StatRowUI>(), icon, nameText, valueText, group, minus, plus, pending);
        return row;
    }

    private void BuildAllocation(Transform row, out RectTransform group, out Button minus, out Button plus, out TMP_Text pending)
    {
        group = ui.PlaceMiddleRight(ui.Empty("Allocation", row).transform, 0f, AllocationWidth, RowHeight);
        minus = BuildButton(group, "Minus", "-");
        ui.PlaceMiddleLeft(minus, 0f, ButtonSize, ButtonSize);
        plus = BuildButton(group, "Plus", "+");
        ui.PlaceMiddleRight(plus, 0f, ButtonSize, ButtonSize);

        pending = ui.Text(UIKitPrefabFactory.TextSmallName, group, "Pending", string.Empty,
            UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Center);
        ui.Stretch(pending, ButtonSize, ButtonSize, 0f, 0f);
        group.gameObject.SetActive(false);
    }

    private Button BuildButton(Transform parent, string objectName, string label)
    {
        GameObject buttonObject = ui.Kit(UIKitPrefabFactory.ButtonName, parent, objectName);
        TMP_Text text = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            text.alignment = TextAlignmentOptions.Center;
            ui.Stretch(text, 0f, 0f, 0f, 0f);
            ui.ThemeText(text, UITextStyleRole.Small, UITextColorRole.Primary, true);
        }

        UISelectionFeedback feedback = polish.AddSelectionFeedback(buttonObject, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Size, GrowPixels = new Vector2(2f, 2f), LiftPixels = 0f, PressPixels = 1f, FrameOutset = 1f
        });
        SetDeselectOnPointerExit(feedback);
        return buttonObject.GetComponent<Button>();
    }

    // No grow or press: the rows sit in a layout group. The outline and the value's accent colour are the highlight.
    private void AddFeedback(GameObject row, TMP_Text valueText)
    {
        UISelectionFeedback feedback = polish.AddSelectionFeedback(row, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Scale, GrowPixels = Vector2.zero, LiftPixels = 0f, PressPixels = 0f,
            FrameOutset = 0f, HighlightTexts = new[] { valueText }
        });
        SetDeselectOnPointerExit(feedback);
    }

    // So the tooltip hides when the mouse leaves; controllers keep their selection.
    private void SetDeselectOnPointerExit(UISelectionFeedback feedback)
    {
        SerializedObject fields = new SerializedObject(feedback);
        writer.SetBool(fields, "deselectOnPointerExit", true);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void WireRow(StatRowUI rowUI, Image icon, TMP_Text nameText, TMP_Text valueText, RectTransform group,
        Button minus, Button plus, TMP_Text pending)
    {
        SerializedObject fields = new SerializedObject(rowUI);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "nameText", nameText);
        writer.SetObject(fields, "valueText", valueText);
        writer.SetObject(fields, "allocationGroup", group);
        writer.SetObject(fields, "minusButton", minus);
        writer.SetObject(fields, "plusButton", plus);
        writer.SetObject(fields, "pendingText", pending);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(Folder)) return;
        int split = Folder.LastIndexOf('/');
        AssetDatabase.CreateFolder(Folder.Substring(0, split), Folder.Substring(split + 1));
    }
}
