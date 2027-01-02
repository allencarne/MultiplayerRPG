using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EquipmentSlot : ThemedElement, IDropHandler
{
    // References
    [SerializeField] EquipmentManager equipmentManager;
    public InventorySlotData SlotData;

    // UI
    public Image itemIcon;
    public Image itemBackground;
    public Image image_QualityBorder;

    // Value
    public int index;

    protected override void ApplyTheme(UITheme theme)
    {
        if (SlotData?.item != null) AddItem(SlotData);
    }

    public void AddItem(InventorySlotData data)
    {
        SlotData = data;

        itemIcon.sprite = data.item.Icon;
        itemIcon.enabled = true;

        if (Theme != null)
        {
            itemBackground.color = Theme.Items.GetRarityColor(data.rarity);
            image_QualityBorder.color = Theme.Items.GetQualityColor(data.quality);
        }
        itemBackground.enabled = true;
        image_QualityBorder.enabled = true;
    }

    public void ClearSlot()
    {
        SlotData = null;

        itemIcon.sprite = null;
        itemIcon.enabled = false;

        itemBackground.enabled = false;

        image_QualityBorder.enabled = false;
    }

    public void UseItem()
    {
        if (SlotData != null) equipmentManager.UnEquip(index);
    }

    public void OnDrop(PointerEventData eventData)
    {
        ItemDrag draggedItem = eventData.pointerDrag?.GetComponent<ItemDrag>();
        if (draggedItem == null) return;
        if (!draggedItem.canDrag) return;

        InventorySlot fromSlot = draggedItem.inventorySlot;
        if (fromSlot?.slotData?.item == null) return;

        // Only accept equipment that belongs to this slot type
        if (fromSlot.slotData.item is Equipment equip && (int)equip.equipmentType == index)
        {
            equipmentManager.Equip(fromSlot.slotData);
        }
    }
}