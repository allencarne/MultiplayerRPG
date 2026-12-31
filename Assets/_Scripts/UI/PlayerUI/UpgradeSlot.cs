using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Takes equipment dropped on the upgrade window, or sent from an item's Upgrade button, and hands it
/// to the window, which takes it out of the bags while it's being upgraded.
/// </summary>
public class UpgradeSlot : MonoBehaviour, IDropHandler
{
    [SerializeField] UpgradeUI upgradeUI;

    [Tooltip("The old material list, kept only so the Upgrade Panel Setup tool can copy it onto UpgradeUI. Delete with that tool.")]
    [SerializeField, HideInInspector] private Item[] collectables;

    public void OnDrop(PointerEventData eventData)
    {
        ItemDrag draggedItem = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<ItemDrag>() : null;
        if (draggedItem == null || !draggedItem.canDrag) return;
        draggedItem.ClaimDrop();
        UpgradeAttempt(draggedItem.inventorySlot);
    }

    public void UpgradeAttempt(InventorySlot fromSlot)
    {
        if (fromSlot == null || fromSlot.slotData == null) return;
        if (upgradeUI != null) upgradeUI.SelectItem(fromSlot);
        else Debug.LogError($"{name}: UpgradeSlot has no UpgradeUI.", this);
    }
}
