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
public class LootLog : MonoBehaviour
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

    [Header("Required level colours (match the bag slots)")]
    [SerializeField] private Color upgradeColor = new Color(0.447f, 0.835f, 0.447f, 1f);
    [SerializeField] private Color downgradeColor = new Color(0.431f, 0.431f, 0.431f, 1f);
    [SerializeField] private Color sameLevelColor = new Color(0.718f, 0.718f, 0.718f, 1f);

    // Oldest first, so the newest line is last and sits at the bottom.
    private readonly List<LootLogRow> lines = new List<LootLogRow>();
    private readonly List<LootLogRow> freeRows = new List<LootLogRow>();

    private void OnEnable()
    {
        if (inventory == null)
        {
            Debug.LogWarning($"{name}: LootLog has no Inventory, so pickups won't show.", this);
            return;
        }
        inventory.OnItemAdded.AddListener(AddLine);
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnItemAdded.RemoveListener(AddLine);
    }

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
        LootLogRow row = TakeRow();
        if (row == null) return;

        row.Show(data, IsUsable(data.item), GetLevelColor(data), Time.unscaledTime + lineLifetime);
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

    private Color GetLevelColor(InventorySlotData data)
    {
        if (data.item is not Equipment equipment || equipmentManager == null || equipmentManager.currentEquipment == null) return sameLevelColor;
        InventorySlotData worn = equipmentManager.currentEquipment[(int)equipment.equipmentType];
        // Picked-up gear that went straight on was an upgrade over an empty slot.
        if (worn == null || ReferenceEquals(worn, data)) return upgradeColor;
        if (equipment.ItemStatRules == null) return sameLevelColor;

        int comparison = equipment.ItemStatRules.CompareBudget(data, worn);
        if (comparison > 0) return upgradeColor;
        return comparison < 0 ? downgradeColor : sameLevelColor;
    }
}
