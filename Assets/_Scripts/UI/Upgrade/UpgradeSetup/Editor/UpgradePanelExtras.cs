using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time, after the upgrade window is built. Adds to it: a clickable item slot that shows the item's
/// tooltip and takes the item out, a small X button by it, and tooltips on the coin and material costs.
/// Wires the new UpgradeUI fields.
/// </summary>
public class UpgradePanelExtras
{
    private const string CoinItemPath = "Assets/ScriptableObjects/Item/Currency/SO_Item_Currency_Coin.asset";
    private const float RemoveButtonSize = 11f;

    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UpgradePanelShell shell;

    public UpgradePanelExtras(SerializedFieldWriter writer, UIKitElements kit, UpgradePanelShell shell)
    {
        this.writer = writer;
        this.kit = kit;
        this.shell = shell;
    }

    public bool Add(GameObject root, UpgradeUI panel, StringBuilder report)
    {
        Transform window = panel.transform.Find(UpgradePanelShell.WindowObjectName);
        RectTransform itemSlot = window != null ? shell.Find<RectTransform>(window, "Item Slot") : null;
        if (itemSlot == null)
        {
            report.AppendLine("FAILED: the Upgrade Panel has no new window with an 'Item Slot'. Press Build Upgrade Panel first.");
            return false;
        }
        if (itemSlot.GetComponent<UpgradeHoverTarget>() != null)
        {
            report.AppendLine("Stopped: the item slot already has its tooltip, so this has already run.");
            return false;
        }

        SerializedObject fields = new SerializedObject(panel);
        (Button itemButton, UpgradeHoverTarget itemHover) = MakeItemSlotClickable(itemSlot);
        Button remove = AddRemoveButton(itemSlot.parent);
        UpgradeHoverTarget coinHover = AddHover(fields.FindProperty("coinCostText").objectReferenceValue as Graphic);
        UpgradeHoverTarget iconHover = AddHover(fields.FindProperty("materialIcon").objectReferenceValue as Graphic);
        UpgradeHoverTarget costHover = AddHover(fields.FindProperty("materialCostText").objectReferenceValue as Graphic);

        Player player = root.GetComponentInChildren<Player>(true);
        Item coin = AssetDatabase.LoadAssetAtPath<Item>(CoinItemPath);
        writer.SetObject(fields, "player", player);
        writer.SetObject(fields, "itemButton", itemButton);
        writer.SetObject(fields, "itemHover", itemHover);
        writer.SetObject(fields, "removeButton", remove);
        writer.SetObject(fields, "coinHover", coinHover);
        writer.SetObject(fields, "coinItem", coin);
        SetHovers(fields.FindProperty("materialHovers"), iconHover, costHover);
        fields.ApplyModifiedPropertiesWithoutUndo();

        report.AppendLine("Made the item slot show the item's tooltip; clicking or right-clicking it takes the item out.");
        report.AppendLine("Added a small X button by the item that takes it out.");
        report.AppendLine("Added tooltips to the coin cost and the material.");
        if (player == null) report.AppendLine("WARNING: found no Player: set UpgradeUI's Player by hand, or tooltips won't show.");
        if (coin == null) report.AppendLine($"WARNING: no coin item at {CoinItemPath}: the coin tooltip will have no icon.");
        if (coinHover == null || iconHover == null || costHover == null) report.AppendLine("WARNING: a cost text or icon was missing, so it has no tooltip.");
        return true;
    }

    private (Button button, UpgradeHoverTarget hover) MakeItemSlotClickable(RectTransform itemSlot)
    {
        Image frame = itemSlot.GetComponent<Image>();
        if (frame != null)
        {
            frame.raycastTarget = true;
            kit.Record(frame);
        }
        // No selection feedback: the slot's UIPunch already scales it, and two scalers would fight.
        Button button = itemSlot.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = frame;
        UpgradeHoverTarget hover = itemSlot.gameObject.AddComponent<UpgradeHoverTarget>();
        return (button, hover);
    }

    private Button AddRemoveButton(Transform itemArea)
    {
        GameObject remove = kit.Kit(UIKitPrefabFactory.ButtonName, itemArea, "Remove Button");
        kit.PlaceTopRight(remove.transform, 3f, 3f, RemoveButtonSize, RemoveButtonSize);
        shell.SetButtonLabel(remove, "x");
        // Shown by the panel while an item is in.
        remove.SetActive(false);

        // Long names stop before the X instead of running under it.
        Transform itemName = itemArea.Find("Item Name");
        if (itemName is RectTransform nameRect) nameRect.offsetMax = new Vector2(-(RemoveButtonSize + 6f), nameRect.offsetMax.y);
        return remove.GetComponent<Button>();
    }

    private UpgradeHoverTarget AddHover(Graphic graphic)
    {
        if (graphic == null) return null;
        graphic.raycastTarget = true;
        kit.Record(graphic);
        return graphic.gameObject.AddComponent<UpgradeHoverTarget>();
    }

    private void SetHovers(SerializedProperty array, params UpgradeHoverTarget[] hovers)
    {
        if (array == null) return;
        int count = 0;
        foreach (UpgradeHoverTarget hover in hovers) if (hover != null) count++;
        array.arraySize = count;
        int index = 0;
        foreach (UpgradeHoverTarget hover in hovers)
        {
            if (hover == null) continue;
            array.GetArrayElementAtIndex(index).objectReferenceValue = hover;
            index++;
        }
    }
}
