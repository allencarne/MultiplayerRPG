using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows each pickup as its own line, newest at the bottom. A line slides in, stays a few seconds, then
/// fades out, oldest first, while the lines left glide into place. Lines are drawn like bag slots
/// (rarity, quality, red when unusable, required level or stack count) with the name in its rarity colour.
/// </summary>
/// <remarks>
/// Local display only: the server decides what is picked up, and this shows what the inventory was told.
/// Rows are reused rather than created and destroyed per pickup.
/// </remarks>
public class LootLog : ThemedElement
{
    [SerializeField] private Inventory inventory;
    [Tooltip("Compares picked-up equipment with what's worn, to colour its required level like the bags do.")]
    [SerializeField] private EquipmentManager equipmentManager;
    [SerializeField] private LootLogRow rowPrefab;

    [Header("Lines")]
    [Tooltip("Seconds a line stays before it fades out.")]
    [SerializeField] private float lineLifetime = 5f;
    [Tooltip("More lines than this and the oldest starts fading early.")]
    [SerializeField, Min(1)] private int maxLines = 5;
    [Tooltip("UI pixels from one line to the next.")]
    [SerializeField] private float lineSpacing = 24f;

    // Oldest first, so the newest line is last and sits at the bottom.
    private readonly List<LootLogRow> lines = new List<LootLogRow>();
    private readonly List<LootLogRow> freeRows = new List<LootLogRow>();

    protected override void OnEnable()
    {
        base.OnEnable();
        if (inventory == null)
        {
            Debug.LogWarning($"{name}: LootLog has no Inventory, so pickups won't show.", this);
            return;
        }
        inventory.OnItemAdded.AddListener(AddLine);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (inventory != null) inventory.OnItemAdded.RemoveListener(AddLine);
    }

    // Lines last a few seconds, so new lines pick up a theme change; no need to repaint old ones.
    protected override void ApplyTheme(UITheme theme) { }

    private void Update()
    {
        if (lines.Count == 0) return;
        float now = Time.unscaledTime;
        bool hasReleased = false;
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            LootLogRow row = lines[i];
            if (row.HasLeft)
            {
                Release(i);
                hasReleased = true;
            }
            else if (!row.IsLeaving && now >= row.ExpiresAt) row.Leave();
        }
        if (hasReleased) UpdatePlaces();
    }

    private void AddLine(InventorySlotData data)
    {
        if (data?.item == null) return;
        if (Theme == null)
        {
            Debug.LogWarning($"{name}: LootLog has no UI theme yet, so the pickup isn't shown.", this);
            return;
        }
        LootLogRow row = TakeRow();
        if (row == null) return;

        row.Show(data, IsUsable(data.item), GetLevelColor(data, Theme.Items), Theme, Time.unscaledTime + lineLifetime);
        row.PlaceAt(0f);
        lines.Add(row);
        TrimToMaxLines();
        UpdatePlaces();
    }

    private LootLogRow TakeRow()
    {
        int last = freeRows.Count - 1;
        if (last >= 0)
        {
            LootLogRow reused = freeRows[last];
            freeRows.RemoveAt(last);
            return reused;
        }
        if (rowPrefab == null)
        {
            Debug.LogWarning($"{name}: LootLog has no row prefab, so pickups won't show.", this);
            return null;
        }
        return Instantiate(rowPrefab, transform);
    }

    private void Release(int index)
    {
        LootLogRow row = lines[index];
        lines.RemoveAt(index);
        row.gameObject.SetActive(false);
        freeRows.Add(row);
    }

    // Counts back from the newest; lines past the limit start fading, but keep their place until gone.
    private void TrimToMaxLines()
    {
        int staying = 0;
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            if (lines[i].IsLeaving) continue;
            staying++;
            if (staying > maxLines) lines[i].Leave();
        }
    }

    private void UpdatePlaces()
    {
        int newest = lines.Count - 1;
        for (int i = 0; i < lines.Count; i++) lines[i].MoveTo((newest - i) * lineSpacing);
    }

    // The same rule as the bag slots: equipment the player is too low level (or the wrong class) for.
    private bool IsUsable(Item item)
    {
        if (item is not Equipment equipment || inventory.Stats == null) return true;
        return equipment.CanPlayerUse(inventory.Stats);
    }

    // The same colours as the bag slots' required level.
    private Color GetLevelColor(InventorySlotData data, UIItemPalette colors)
    {
        if (data.item is not Equipment equipment || equipmentManager == null || equipmentManager.currentEquipment == null) return colors.CompareSame;
        InventorySlotData worn = equipmentManager.currentEquipment[(int)equipment.equipmentType];
        // Picked-up gear that went straight on was an upgrade over an empty slot.
        if (worn == null || ReferenceEquals(worn, data)) return colors.CompareBetter;
        if (equipment.ItemStatRules == null) return colors.CompareSame;

        int comparison = equipment.ItemStatRules.CompareBudget(data, worn);
        if (comparison > 0) return colors.CompareBetter;
        return comparison < 0 ? colors.CompareWorse : colors.CompareSame;
    }
}
