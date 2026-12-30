using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Inventory migration. Finds the existing panel's objects, through the
/// scripts' own references where they exist, so they can be moved and restyled rather than rebuilt.
/// Keeping them keeps every slot's wiring (equipment manager, tooltip, context menu, vendor...).
/// </summary>
public class InventoryPanelParts
{
    public RectTransform Root { get; private set; }
    public Transform OldTitleBar { get; private set; }
    public Transform OldButtonsRow { get; private set; }
    public DragUI OldDrag { get; private set; }
    public Button CloseButton { get; private set; }
    public Button ZoomInButton { get; private set; }
    public Button ZoomOutButton { get; private set; }
    public RectTransform Equipment { get; private set; }
    public RectTransform PlayerPreview { get; private set; }
    public EquipmentSlot[] EquipmentSlots { get; private set; }
    public ConsumableSlot[] ConsumableSlots { get; private set; }
    public RectTransform Inventory { get; private set; }
    public TMP_Text CoinText { get; private set; }
    public Button StackButton { get; private set; }
    public Button SortButton { get; private set; }

    public bool TryRead(GameObject prefabRoot, out string problem)
    {
        problem = null;
        PlayerUI playerUI = prefabRoot.GetComponentInChildren<PlayerUI>(true);
        if (playerUI == null) return Fail("No PlayerUI found in the player prefab.", out problem);

        GameObject panel = new SerializedObject(playerUI).FindProperty("inventoryPanel")?.objectReferenceValue as GameObject;
        if (panel == null) return Fail("PlayerUI's Inventory Panel reference is empty.", out problem);
        Root = (RectTransform)panel.transform;

        InventoryUI inventoryUI = prefabRoot.GetComponentInChildren<InventoryUI>(true);
        EquipmentUI equipmentUI = prefabRoot.GetComponentInChildren<EquipmentUI>(true);
        if (inventoryUI == null || equipmentUI == null) return Fail("Couldn't find InventoryUI and EquipmentUI.", out problem);

        Inventory = new SerializedObject(inventoryUI).FindProperty("itemsParent")?.objectReferenceValue as RectTransform;
        Equipment = equipmentUI.equipmentItemsParent as RectTransform;
        CoinText = inventoryUI.CoinText;
        if (Inventory == null || Equipment == null || CoinText == null)
            return Fail("InventoryUI's Items Parent or Coin Text, or EquipmentUI's Equipment Items Parent, is empty.", out problem);

        EquipmentSlots = Equipment.GetComponentsInChildren<EquipmentSlot>(true);
        ConsumableSlots = Equipment.GetComponentsInChildren<ConsumableSlot>(true);
        return TryReadNamedObjects(out problem);
    }

    // These have no script reference to them, so they are found by name inside the panel.
    private bool TryReadNamedObjects(out string problem)
    {
        OldTitleBar = Find("TitleBar");
        OldButtonsRow = Find("InvenButtons");
        PlayerPreview = Find("Player Preview") as RectTransform;
        OldDrag = OldTitleBar != null ? OldTitleBar.GetComponent<DragUI>() : null;
        CloseButton = FindButton("_CloseButton");
        ZoomInButton = FindButton("_+");
        ZoomOutButton = FindButton("_-");
        StackButton = FindButton("Button_Stack");
        SortButton = FindButton("Button_Sort");

        problem = null;
        if (OldTitleBar == null || OldDrag == null) problem = "Couldn't find the panel's 'TitleBar' with its DragUI.";
        else if (CloseButton == null || ZoomInButton == null || ZoomOutButton == null) problem = "Couldn't find the '_CloseButton', '_+' and '_-' buttons.";
        else if (StackButton == null || SortButton == null) problem = "Couldn't find 'Button_Stack' and 'Button_Sort'.";
        else if (EquipmentSlots.Length != 8) problem = $"Expected 8 equipment slots, found {EquipmentSlots.Length}.";
        return problem == null;
    }

    private Transform Find(string objectName)
    {
        foreach (Transform child in Root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == objectName) return child;
        }
        return null;
    }

    private Button FindButton(string objectName) => Find(objectName) is Transform found ? found.GetComponent<Button>() : null;

    private bool Fail(string message, out string problem)
    {
        problem = message;
        return false;
    }
}
