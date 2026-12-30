using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Inventory migration. Gives item slots a themed frame and swaps their
/// old hover zoom (SelectedOnPointerEnter) for UISelectionFeedback: the slot's Border becomes an
/// accent outline that pulses while the slot is selected.
/// </summary>
/// <remarks>
/// The Border keeps its Button, ItemToolTip and ItemDrag, so clicking, tooltips and dragging work as before.
/// deselectOnPointerExit keeps the old "mouse leaves, tooltip hides" behaviour.
/// </remarks>
public class InventorySlotRestyler
{
    public const string FrameName = "Slot Frame";

    private const float FrameSize = 18f;
    private const float SilhouetteAlpha = 0.4f;

    private readonly InventoryPanelElements ui;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public InventorySlotRestyler(InventoryPanelElements ui, UIPolishFactory polish, SerializedFieldWriter writer,
        List<string> report)
    {
        this.ui = ui;
        this.polish = polish;
        this.writer = writer;
        this.report = report;
    }

    public void RestyleInventorySlotPrefab(GameObject prefabAsset)
    {
        EditPrefab(prefabAsset, root =>
        {
            AddFrame(root.transform);
            RestyleBorder(root.transform.Find("Border"), true);
            if (root.transform.Find("Sprite/Item Number Text")?.GetComponent<TMP_Text>() is TMP_Text number)
            {
                // InventorySlot colours this (upgrade, downgrade, stack count), so the theme sets only font and size.
                ui.ThemeText(number, UITextStyleRole.Number, UITextColorRole.Primary, false);
            }
        });
    }

    public void RestyleEquipmentSlotPrefab(GameObject prefabAsset)
    {
        EditPrefab(prefabAsset, root =>
        {
            AddFrame(root.transform);
            RestyleBorder(root.transform.Find("Border"), true);
            // The empty-slot silhouette (helm, chest...) reads as a hint, not as an item.
            if (root.transform.Find("Background")?.GetComponent<Image>() is Image silhouette)
            {
                Color color = silhouette.color;
                color.a = SilhouetteAlpha;
                silhouette.color = color;
            }
        });
    }

    /// <summary>
    /// The potion and food slots keep their own round outline, so it stays visible and just grows when
    /// selected, rather than becoming the pulsing frame.
    /// </summary>
    public void RestyleConsumableSlot(ConsumableSlot slot)
    {
        RestyleBorder(slot.transform.Find("Border"), false);
    }

    private void EditPrefab(GameObject prefabAsset, System.Action<GameObject> edit)
    {
        string path = AssetDatabase.GetAssetPath(prefabAsset);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            report.Add(saved ? $"Restyled {prefabAsset.name}." : $"FAILED to save {prefabAsset.name}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void AddFrame(Transform slot)
    {
        if (slot.Find(FrameName) != null) return;
        GameObject frame = ui.Empty(FrameName, slot);
        frame.transform.SetAsFirstSibling(); // Drawn behind the item background and icon.
        // A new RectTransform is already centred in its parent; only the size needs setting.
        ((RectTransform)frame.transform).sizeDelta = new Vector2(FrameSize, FrameSize);
        ui.ThemeImage(frame, UIImageRole.Slot, false);
    }

    private void RestyleBorder(Transform border, bool borderIsSelectionFrame)
    {
        if (border == null)
        {
            report.Add("WARNING: a slot has no 'Border' child; its hover effect was not changed.");
            return;
        }
        if (border.GetComponent<UISelectionFeedback>() != null) return;

        foreach (SelectedOnPointerEnter old in border.GetComponents<SelectedOnPointerEnter>()) Object.DestroyImmediate(old);
        if (border.TryGetComponent(out Button button)) button.transition = Selectable.Transition.None;

        Image image = border.GetComponent<Image>();
        if (borderIsSelectionFrame && image != null)
        {
            Color hidden = ui.Theme.GetTextColor(UITextColorRole.Accent);
            hidden.a = 0f; // Invisible until selected; the Slot Frame is the resting look.
            image.color = hidden;
        }

        UISelectionFeedback feedback = polish.AddSelectionFeedback(border.gameObject, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Size, GrowPixels = new Vector2(2f, 2f), LiftPixels = 0f, PressPixels = 2f,
            FrameOutset = -1f, HighlightTexts = new TMP_Text[0]
        });

        SerializedObject fields = new SerializedObject(feedback);
        writer.SetBool(fields, "deselectOnPointerExit", true);
        writer.SetObject(fields, "selectionFrame", borderIsSelectionFrame ? image : null);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
