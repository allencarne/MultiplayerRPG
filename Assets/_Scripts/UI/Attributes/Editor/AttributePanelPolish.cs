using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME editor tool, run after the Attribute Panel Migration. Updates what that built:
/// rows fade in while their icon and + pop (no more bulging rows), the + glows while points are
/// left, the - and count only appear once points are assigned, the -/+ are bigger and easier to
/// hover, the Apply button glows while points wait to be applied, and the points text pulses.
/// Delete it with the rest of the Attributes/Editor folder.
/// </summary>
/// <remarks>Edits the row prefab in place, so the rows in the player prefab keep their settings.</remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Attribute Panel Polish")]
public class AttributePanelPolish : ScriptableObject
{
    private const string DialogTitle = "Attribute Panel Polish";
    private const string GlowName = "Glow";
    private const float ButtonWidth = 12f;
    private const float RowHeight = 10f;
    private const float AllocationWidth = 38f;
    // Negative padding grows the clickable area past the drawn button: 14x12 instead of 12x10.
    private readonly Vector4 hitPadding = new Vector4(-1f, -1f, -1f, -1f);

    [SerializeField] private UIThemeSettings themeSettings;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject statRowPrefab;

    private SerializedFieldWriter writer;
    private UIKitElements ui;
    private List<string> report;

    private void Reset()
    {
        themeSettings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Prefab_Player.prefab");
        statRowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StatRowPrefabBuilder.PrefabPath);
    }

    public void Apply()
    {
        if (!CanApply(out string problem))
        {
            Show(problem);
            return;
        }
        if (!EditorUtility.DisplayDialog(DialogTitle,
                $"This edits and saves {statRowPrefab.name} and {playerPrefab.name}.\n\nEdit > Undo can't reverse it. Commit first.\n\nContinue?",
                "Apply", "Cancel"))
        {
            return;
        }

        writer = new SerializedFieldWriter();
        ui = new UIKitElements(themeSettings, themeSettings.DefaultTheme, writer);
        report = new List<string> { "Done. Check the panel in Play Mode, then commit.\n" };
        EditPrefab(statRowPrefab, PolishRow);
        EditPrefab(playerPrefab, PolishPanel);
        Show(string.Join("\n", report));
    }

    private void PolishRow(GameObject row)
    {
        if (row.GetComponent<UIRevealParts>() != null)
        {
            report.Add($"Skipped {statRowPrefab.name}: already polished.");
            return;
        }

        StatRowUI rowUI = row.GetComponent<StatRowUI>();
        SerializedObject rowFields = new SerializedObject(rowUI);
        Button plus = (Button)rowFields.FindProperty("plusButton").objectReferenceValue;
        Button minus = (Button)rowFields.FindProperty("minusButton").objectReferenceValue;
        RectTransform pending = ((Component)rowFields.FindProperty("pendingText").objectReferenceValue).GetComponent<RectTransform>();
        RectTransform group = (RectTransform)rowFields.FindProperty("allocationGroup").objectReferenceValue;
        RectTransform icon = ((Component)rowFields.FindProperty("icon").objectReferenceValue).GetComponent<RectTransform>();

        // Plus on the right edge, the count left of it, minus left of that: the + never moves.
        group.sizeDelta = new Vector2(AllocationWidth, RowHeight);
        ui.PlaceMiddleRight(plus, 0f, ButtonWidth, RowHeight);
        ui.PlaceMiddleRight(pending, ButtonWidth + 1f, ButtonWidth, RowHeight);
        ui.PlaceMiddleRight(minus, AllocationWidth - ButtonWidth, ButtonWidth, RowHeight);
        plus.image.raycastPadding = hitPadding;
        minus.image.raycastPadding = hitPadding;
        ui.Record(plus.image);
        ui.Record(minus.image);

        writer.SetObject(rowFields, "plusGlow", AddGlow(plus));
        rowFields.ApplyModifiedPropertiesWithoutUndo();

        CanvasGroup fade = row.GetComponent<CanvasGroup>();
        if (fade == null) fade = row.AddComponent<CanvasGroup>();
        SerializedObject reveal = new SerializedObject(row.AddComponent<UIRevealParts>());
        writer.SetObjectArray(reveal, "popTargets", new Object[] { icon, (RectTransform)plus.transform });
        writer.SetObject(reveal, "fadeGroup", fade);
        reveal.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Polished {statRowPrefab.name}: fade-in with popping icon and +, glowing +, bigger -/+, - and count only while points are assigned.");
    }

    private void PolishPanel(GameObject root)
    {
        AttributePoints points = root.GetComponentInChildren<AttributePoints>(true);
        AttributeUI attributeUI = root.GetComponentInChildren<AttributeUI>(true);
        if (points == null || attributeUI == null)
        {
            report.Add($"FAILED: couldn't find AttributePoints and AttributeUI in {playerPrefab.name}.");
            return;
        }

        SerializedObject pointFields = new SerializedObject(points);
        if (pointFields.FindProperty("applyGlow").objectReferenceValue == null
            && pointFields.FindProperty("applyButton").objectReferenceValue is Button apply)
        {
            writer.SetObject(pointFields, "applyGlow", AddGlow(apply));
            pointFields.ApplyModifiedPropertiesWithoutUndo();
            report.Add("Added a glow to the Apply button, shown while points wait to be applied.");
        }

        SerializedObject uiFields = new SerializedObject(attributeUI);
        if (uiFields.FindProperty("pointsPulse").objectReferenceValue == null
            && uiFields.FindProperty("txt_PlayerAP").objectReferenceValue is Graphic pointsText)
        {
            UIPulse pulse = AddPulse(pointsText.gameObject, pointsText, 5f, 0.35f, 1f);
            writer.SetObject(uiFields, "pointsPulse", pulse);
            uiFields.ApplyModifiedPropertiesWithoutUndo();
            report.Add("The \"to spend\" text now pulses while points are left.");
        }
    }

    // A soft accent fill over the button face, under its label. Scripts turn it on and off.
    private GameObject AddGlow(Button button)
    {
        Transform existing = button.transform.Find(GlowName);
        if (existing != null) return existing.gameObject;

        GameObject glow = ui.Empty(GlowName, button.transform);
        glow.transform.SetAsFirstSibling();
        ui.Stretch(glow.transform, 0f, 0f, 0f, 0f);

        Image image = glow.AddComponent<Image>();
        Sprite sprite = themeSettings.DefaultTheme.ButtonSprite;
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        Color color = themeSettings.DefaultTheme.GetTextColor(UITextColorRole.Accent);
        color.a = 0f;
        image.color = color;

        AddPulse(glow, image, 6f, 0f, 0.55f);
        glow.SetActive(false);
        return glow;
    }

    private UIPulse AddPulse(GameObject target, Graphic graphic, float speed, float minAlpha, float maxAlpha)
    {
        UIPulse pulse = target.AddComponent<UIPulse>();
        SerializedObject fields = new SerializedObject(pulse);
        writer.SetObject(fields, "themeSettings", themeSettings);
        writer.SetObject(fields, "target", graphic);
        writer.SetEnum(fields, "colorRole", (int)UITextColorRole.Accent);
        writer.SetFloat(fields, "speed", speed);
        writer.SetFloat(fields, "minAlpha", minAlpha);
        writer.SetFloat(fields, "maxAlpha", maxAlpha);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return pulse;
    }

    private void EditPrefab(GameObject prefabAsset, System.Action<GameObject> edit)
    {
        string path = AssetDatabase.GetAssetPath(prefabAsset);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) report.Add($"FAILED to save {prefabAsset.name}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool CanApply(out string problem)
    {
        problem = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode) problem = "Exit Play Mode first.";
        else if (PrefabStageUtility.GetCurrentPrefabStage() != null) problem = "Close Prefab Mode first (save or discard your changes).";
        else if (themeSettings == null || themeSettings.DefaultTheme == null) problem = "Assign SO_UIThemeSettings (with a Default Theme).";
        else if (playerPrefab == null || statRowPrefab == null) problem = "Assign the player prefab and Prefab_UI_StatRow.";
        else if (statRowPrefab.GetComponent<StatRowUI>() == null) problem = "Prefab_UI_StatRow has no StatRowUI. Run the Attribute Panel Migration first.";
        return problem == null;
    }

    private void Show(string message) => EditorUtility.DisplayDialog(DialogTitle, message, "OK");
}
