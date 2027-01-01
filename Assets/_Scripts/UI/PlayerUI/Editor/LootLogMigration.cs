using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME tool for the loot log makeover. Delete this and its editor once it has been run and checked.
/// Row prefab: wraps the visuals in a Content child (moved, not rebuilt) that slides and fades, adds a
/// quality border like the bag slots, themes both texts, stops every part blocking clicks, and wires
/// LootLogRow. Player prefab: both loot logs lose their grid layout (rows now glide to their places),
/// get the row prefab and equipment reference, a line limit, and the mobile one moves clear of the controls.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Loot Log Migration (one-time)")]
public class LootLogMigration : ScriptableObject
{
    private const string RowPrefabPath = "Assets/Prefabs/UI/LootLog/Prefab_UI_LootItem.prefab";
    private const string PlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string InventorySlotPath = "Assets/Prefabs/UI/Slots/Prefab_UI_Inventory_Slot.prefab";
    private const string MobileHudName = "___HUD_M";
    private const string ContentName = "Content";
    private const string QualityBorderName = "QualityBorder";
    private const float RowSize = 24f;

    [Header("Lines")]
    [SerializeField] private int desktopMaxLines = 5;
    [Tooltip("3, plus one while it fades, fits between the skill buttons and the menu bar.")]
    [SerializeField] private int mobileMaxLines = 3;

    [Header("Mobile placement (right edge, from the screen's middle)")]
    [Tooltip("Centre of the newest line: 8 px in from the edge, just above the Mobility and Offensive buttons.")]
    [SerializeField] private Vector2 mobilePosition = new Vector2(-20f, 54f);

    private readonly SerializedFieldWriter writer = new SerializedFieldWriter();
    private readonly StringBuilder report = new StringBuilder();

    public void Run()
    {
        report.Clear();
        UIThemeSettings settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        if (settings == null || settings.DefaultTheme == null)
        {
            EditorUtility.DisplayDialog("Loot Log Migration", "No UI theme settings found at " + UIKitThemeAssetFactory.SettingsPath, "OK");
            return;
        }
        UIKitElements elements = new UIKitElements(settings, settings.DefaultTheme, writer);
        UIPolishFactory polish = new UIPolishFactory(settings, settings.DefaultTheme, writer);
        SaveMotionProfile(polish.Profile);

        bool isRowDone = MigrateRowPrefab(elements, polish);
        if (isRowDone) MigratePlayerPrefab();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Loot Log Migration", report.ToString(), "OK");
    }

    // Writes the new Feed role's default timing into the asset, so it shows up there for tuning.
    private void SaveMotionProfile(UIMotionProfile profile)
    {
        if (profile == null) return;
        EditorUtility.SetDirty(profile);
        report.AppendLine("Motion profile: saved with the new Feed role (tune it in SO_UIMotionProfile).");
    }

    private bool MigrateRowPrefab(UIKitElements elements, UIPolishFactory polish)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(RowPrefabPath);
        try
        {
            if (!TryBuildRow(root, elements, polish)) return false;
            PrefabUtility.SaveAsPrefabAsset(root, RowPrefabPath, out bool isSaved);
            report.AppendLine(isSaved ? "Row prefab: saved." : "Row prefab: FAILED to save.");
            return isSaved;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool TryBuildRow(GameObject root, UIKitElements elements, UIPolishFactory polish)
    {
        Transform content = GetOrCreateContent(root.transform, elements);
        Image background = FindPart<Image>(root.transform, content, "ItemBackground");
        Image icon = FindPart<Image>(root.transform, content, "ItemIcon");
        TMP_Text amount = FindPart<TMP_Text>(root.transform, content, "Amount_Text");
        TMP_Text itemName = FindPart<TMP_Text>(root.transform, content, "Name_Text");
        if (background == null || icon == null || amount == null || itemName == null)
        {
            report.AppendLine("Row prefab: STOPPED, a part is missing (ItemBackground, ItemIcon, Amount_Text or Name_Text).");
            return false;
        }

        SizeRoot(root);
        Image border = GetOrCreateQualityBorder(content, elements);
        MoveInto(content, background, icon, border, amount, itemName); // Bag-slot order: border over icon, text on top.
        ThemeTexts(elements, amount, itemName);
        UIAppear appear = polish.AddAppear(content.gameObject, UIEntranceRole.Feed, UISlideFrom.Right);
        StopBlockingClicks(root);
        WireRow(root, icon, background, border, itemName, amount, appear);
        report.AppendLine("Row prefab: visuals moved into Content, quality border added, texts themed, Feed entrance added, clicks pass through.");
        return true;
    }

    private Transform GetOrCreateContent(Transform root, UIKitElements elements)
    {
        Transform existing = root.Find(ContentName);
        if (existing != null) return existing;
        GameObject content = elements.Empty(ContentName, root);
        elements.Stretch(content.transform, 0f, 0f, 0f, 0f);
        return content.transform;
    }

    // Looks in Content first, so running the tool twice finds the parts it already moved.
    private T FindPart<T>(Transform root, Transform content, string partName) where T : Component
    {
        Transform part = content.Find(partName);
        if (part == null) part = root.Find(partName);
        return part != null ? part.GetComponent<T>() : null;
    }

    private void SizeRoot(GameObject root)
    {
        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(RowSize, RowSize);
        rect.anchoredPosition = Vector2.zero;
    }

    // Copies the bag slot's border, so both show quality the same way.
    private Image GetOrCreateQualityBorder(Transform content, UIKitElements elements)
    {
        Transform existing = content.Find(QualityBorderName);
        Image border = existing != null ? existing.GetComponent<Image>() : elements.Empty(QualityBorderName, content).AddComponent<Image>();
        elements.Place(border, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RowSize, RowSize));

        GameObject slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventorySlotPath);
        InventorySlot slot = slotPrefab != null ? slotPrefab.GetComponent<InventorySlot>() : null;
        Image source = slot != null ? slot.image_QualityBorder : null;
        if (source == null)
        {
            report.AppendLine("Row prefab: WARNING, couldn't read the bag slot's quality border; set its sprite by hand.");
            return border;
        }
        border.sprite = source.sprite;
        border.type = source.type;
        border.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
        return border;
    }

    private void MoveInto(Transform content, params Component[] parts)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i].transform.SetParent(content, false);
            parts[i].transform.SetSiblingIndex(i);
        }
    }

    // Both colours come from the script (rarity, level comparison), so the theme sets only font and size.
    private void ThemeTexts(UIKitElements elements, TMP_Text amount, TMP_Text itemName)
    {
        elements.ThemeText(itemName, UITextStyleRole.Header, UITextColorRole.Primary, false);

        float amountSize = amount.fontSize;
        elements.ThemeText(amount, UITextStyleRole.Number, UITextColorRole.Primary, false);
        // Keeps its 10 px on the 24 px icon; the theme's Number size is for 16 px bag slots.
        amount.fontSize = amountSize;
        SerializedObject fields = new SerializedObject(amount.GetComponent<ThemedText>());
        writer.SetBool(fields, "applySize", false);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    // The log is read-only, so nothing in it may eat a click or a tap meant for the game.
    private void StopBlockingClicks(GameObject root)
    {
        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        foreach (CanvasGroup group in root.GetComponentsInChildren<CanvasGroup>(true))
        {
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }

    private void WireRow(GameObject root, Image icon, Image background, Image border, TMP_Text itemName, TMP_Text amount, UIAppear appear)
    {
        if (!root.TryGetComponent(out LootLogRow row)) row = root.AddComponent<LootLogRow>();
        SerializedObject fields = new SerializedObject(row);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "rarityBackground", background);
        writer.SetObject(fields, "qualityBorder", border);
        writer.SetObject(fields, "nameText", itemName);
        writer.SetObject(fields, "cornerText", amount);
        writer.SetObject(fields, "appear", appear);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void MigratePlayerPrefab()
    {
        LootLogRow rowPrefab = AssetDatabase.LoadAssetAtPath<LootLogRow>(RowPrefabPath);
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            EquipmentManager equipmentManager = root.GetComponentInChildren<EquipmentManager>(true);
            if (equipmentManager == null) report.AppendLine("Player prefab: WARNING, no EquipmentManager, so levels won't show upgrade colours.");
            LootLog[] logs = root.GetComponentsInChildren<LootLog>(true);
            foreach (LootLog log in logs) MigrateLog(log, rowPrefab, equipmentManager);
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool isSaved);
            report.AppendLine(isSaved ? $"Player prefab: saved ({logs.Length} loot logs)." : "Player prefab: FAILED to save.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void MigrateLog(LootLog log, LootLogRow rowPrefab, EquipmentManager equipmentManager)
    {
        bool isMobile = log.transform.parent != null && log.transform.parent.name == MobileHudName;
        if (log.TryGetComponent(out LayoutGroup layout)) DestroyImmediate(layout, true);

        SerializedObject fields = new SerializedObject(log);
        writer.SetObject(fields, "rowPrefab", rowPrefab);
        writer.SetObject(fields, "equipmentManager", equipmentManager);
        writer.SetInt(fields, "maxLines", isMobile ? mobileMaxLines : desktopMaxLines);
        fields.ApplyModifiedPropertiesWithoutUndo();

        if (isMobile) ((RectTransform)log.transform).anchoredPosition = mobilePosition;
        string place = isMobile ? $"mobile, moved to {mobilePosition}" : "desktop, kept in place";
        report.AppendLine($"Loot log ({place}): grid layout removed, row prefab and equipment wired.");
    }
}
