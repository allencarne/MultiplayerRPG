using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Inventory migration. Puts a kit window inside the existing Inventory
/// Panel and moves the existing sections, slots and buttons into it.
/// </summary>
/// <remarks>
/// The panel root keeps its BlockInputUI tag, UIZoom and position, so drops on the panel are still
/// blocked from falling into the world, and saved zoom and dragging still work. The entrance plays on
/// the inner window, so it never fights the zoom scale or a dragged position.
/// Layout, in UI pixels on the 640x360 canvas: window 142x256, content area 134x234.
/// </remarks>
public class InventoryPanelBuilder
{
    public const string WindowName = "Window";
    public const string LegacyName = "Legacy UI (old, disabled)";

    private const float WindowWidth = 142f;
    private const float WindowHeight = 256f;
    private const float ScreenMargin = 10f;
    private const float ContentWidth = 134f;
    private const float EquipmentTop = 10f;
    private const float EquipmentHeight = 89f;
    private const float ToolbarTop = 102f;
    private const float BagLabelTop = 119f;
    private const float BagTop = 128f;
    private const float BagHeight = 106f;
    private const float SlotSize = 16f;

    // Centres in the equipment inset, by EquipmentType: Head, Chest, Legs, Finger, Neck, Weapon, Shoulder, Back.
    // Armour down the left (head, shoulders, chest, legs); jewellery, back and weapon down the right.
    private readonly Vector2[] equipmentCentres =
    {
        new Vector2(13f, 13f), new Vector2(13f, 55f), new Vector2(13f, 76f), new Vector2(121f, 55f),
        new Vector2(121f, 13f), new Vector2(121f, 76f), new Vector2(13f, 34f), new Vector2(121f, 34f)
    };

    private readonly Vector2[] consumableCentres = { new Vector2(56f, 72f), new Vector2(78f, 72f) };

    private readonly InventoryPanelElements ui;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public InventoryPanelBuilder(InventoryPanelElements ui, UIPolishFactory polish, SerializedFieldWriter writer,
        List<string> report)
    {
        this.ui = ui;
        this.polish = polish;
        this.writer = writer;
        this.report = report;
    }

    public void Build(InventoryPanelParts parts)
    {
        PrepareRoot(parts);
        GameObject window = BuildWindow(parts);
        Transform content = window.transform.Find("Content");

        BuildLabel(content, "Equipment Label", "Equipment", 0f);
        BuildEquipment(content, parts);
        BuildToolbar(content, parts);
        BuildLabel(content, "Bag Label", "Bag", BagLabelTop);
        BuildBag(content, parts);
        MoveOldObjectsToLegacy(parts);
    }

    // The root stays the panel PlayerUI opens and closes; the window inside it draws everything.
    private void PrepareRoot(InventoryPanelParts parts)
    {
        RectTransform root = parts.Root;
        root.sizeDelta = new Vector2(WindowWidth, WindowHeight);
        root.anchoredPosition = new Vector2(-(WindowWidth * 0.5f + ScreenMargin), root.anchoredPosition.y);

        if (root.TryGetComponent(out Image oldBackground)) oldBackground.enabled = false;
        if (root.TryGetComponent(out UIBounceAnimation oldBounce))
        {
            Object.DestroyImmediate(oldBounce);
            report.Add("Replaced UIBounceAnimation on the panel with a UIAppear entrance on its new Window.");
        }
    }

    private GameObject BuildWindow(InventoryPanelParts parts)
    {
        GameObject window = ui.Kit(UIKitPrefabFactory.WindowName, parts.Root, WindowName);
        window.transform.SetAsFirstSibling();
        ui.Stretch(window.transform, 0f, 0f, 0f, 0f);
        polish.AddAppear(window, new UIAppearSettings
        {
            Duration = 0.3f, HideDuration = 0.15f, FromOffset = new Vector2(0f, -6f), FromScale = 0.94f
        });

        Transform header = window.transform.Find("HeaderBar");
        TMP_Text title = header.Find("Title").GetComponent<TMP_Text>();
        title.text = "Inventory";
        ui.Record(title);
        ui.Stretch(title.transform, 4f, 40f, 0f, 0f);

        // The panel's own close and zoom buttons move in instead, because they're already wired.
        GameObject kitClose = window.transform.Find("CloseButton").gameObject;
        kitClose.SetActive(false);
        ui.Record(kitClose);
        PlaceHeaderButton(parts.CloseButton, header, 2f);
        PlaceHeaderButton(parts.ZoomInButton, header, 14f);
        PlaceHeaderButton(parts.ZoomOutButton, header, 26f);
        AddHeaderDrag(header.gameObject, parts.OldDrag);
        return window;
    }

    private void PlaceHeaderButton(Button button, Transform header, float fromRight)
    {
        button.transform.SetParent(header, false);
        ui.PlaceTopRight(button.transform, fromRight, 2f, 10f, 10f);
        RestyleButton(button, UITextStyleRole.Body);
    }

    private void AddHeaderDrag(GameObject header, DragUI oldDrag)
    {
        DragUI drag = header.AddComponent<DragUI>();
        SerializedObject oldFields = new SerializedObject(oldDrag);
        SerializedObject fields = new SerializedObject(drag);
        writer.SetObject(fields, "rect", oldFields.FindProperty("rect").objectReferenceValue);
        writer.SetObject(fields, "canvas", oldFields.FindProperty("canvas").objectReferenceValue);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void BuildLabel(Transform content, string objectName, string value, float top)
    {
        TMP_Text label = ui.KitText(UIKitPrefabFactory.TextSmallName, content, objectName, value);
        ui.PlaceTopLeft(label.transform, 2f, top, 100f, 9f);
    }

    private void BuildEquipment(Transform content, InventoryPanelParts parts)
    {
        RectTransform equipment = parts.Equipment;
        equipment.SetParent(content, false);
        ui.PlaceTopLeft(equipment, 0f, EquipmentTop, ContentWidth, EquipmentHeight);
        ui.ThemeImage(equipment.gameObject, UIImageRole.PanelInset, false);

        if (parts.PlayerPreview != null) ui.PlaceCentre(parts.PlayerPreview, 67f, 31f, 54f, 54f);
        foreach (EquipmentSlot slot in parts.EquipmentSlots)
        {
            Vector2 centre = equipmentCentres[Mathf.Clamp(slot.index, 0, equipmentCentres.Length - 1)];
            ui.PlaceCentre(slot.transform, centre.x, centre.y, SlotSize, SlotSize);
            UseAutomaticNavigation(slot.transform.Find("Border"));
        }
        report.Add("Equipment slots: controller navigation switched from hand-set links to Automatic, to match the new layout.");
        for (int i = 0; i < parts.ConsumableSlots.Length && i < consumableCentres.Length; i++)
        {
            ui.PlaceCentre(parts.ConsumableSlots[i].transform, consumableCentres[i].x, consumableCentres[i].y, SlotSize, SlotSize);
        }
        polish.AddStagger(equipment.gameObject, 0.12f, 0.03f);
    }

    // The old hand-set up/down/left/right links pointed at the old slot positions.
    private void UseAutomaticNavigation(Transform border)
    {
        if (border == null || !border.TryGetComponent(out Button button)) return;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        ui.Record(button);
    }

    private void BuildToolbar(Transform content, InventoryPanelParts parts)
    {
        TMP_Text coins = parts.CoinText;
        coins.transform.SetParent(content, false);
        ui.PlaceTopLeft(coins.transform, 2f, ToolbarTop, 80f, 14f);
        coins.alignment = TextAlignmentOptions.MidlineLeft;
        coins.textWrappingMode = TextWrappingModes.NoWrap;
        ui.ThemeText(coins, UITextStyleRole.Body, UITextColorRole.Accent, true);

        parts.SortButton.transform.SetParent(content, false);
        ui.PlaceTopRight(parts.SortButton.transform, 0f, ToolbarTop + 1f, 30f, 12f);
        RestyleButton(parts.SortButton, UITextStyleRole.Small);

        parts.StackButton.transform.SetParent(content, false);
        ui.PlaceTopRight(parts.StackButton.transform, 33f, ToolbarTop + 1f, 30f, 12f);
        RestyleButton(parts.StackButton, UITextStyleRole.Small);
    }

    private void BuildBag(Transform content, InventoryPanelParts parts)
    {
        RectTransform bag = parts.Inventory;
        bag.SetParent(content, false);
        ui.PlaceTopLeft(bag, 0f, BagTop, ContentWidth, BagHeight);
        ui.ThemeImage(bag.gameObject, UIImageRole.PanelInset, false);

        if (bag.TryGetComponent(out GridLayoutGroup grid))
        {
            grid.padding = new RectOffset(4, 4, 4, 4);
            grid.cellSize = new Vector2(18f, 18f);
            grid.spacing = new Vector2(2f, 2f);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
        }
        else
        {
            report.Add("WARNING: the bag has no GridLayoutGroup, so its slots were not re-laid out.");
        }
        polish.AddStagger(bag.gameObject, 0.2f, 0.012f);
    }

    /// <summary>Kit look and selection feedback for an existing button, keeping its click listeners.</summary>
    private void RestyleButton(Button button, UITextStyleRole labelRole)
    {
        foreach (SelectedOnPointerEnter old in button.GetComponents<SelectedOnPointerEnter>()) Object.DestroyImmediate(old);
        ui.ThemeButton(button);

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            ui.Stretch(label.transform, 0f, 0f, 0f, 0f);
            label.alignment = TextAlignmentOptions.Center;
            ui.ThemeText(label, labelRole, UITextColorRole.Primary, true);
        }

        polish.AddSelectionFeedback(button.gameObject, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Size, GrowPixels = new Vector2(2f, 2f), LiftPixels = 0f, PressPixels = 1f
        });
    }

    private void MoveOldObjectsToLegacy(InventoryPanelParts parts)
    {
        GameObject legacy = ui.Empty(LegacyName, parts.Root);
        legacy.SetActive(false);
        parts.OldTitleBar.SetParent(legacy.transform, false);
        if (parts.OldButtonsRow != null) parts.OldButtonsRow.SetParent(legacy.transform, false);
        report.Add($"Moved the old title bar and button row into '{LegacyName}' (disabled). Delete it by hand once you're happy.");
    }
}
