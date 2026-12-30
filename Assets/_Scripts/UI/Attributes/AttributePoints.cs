using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Spending attribute points in the Attribute panel. The rows' -/+ buttons only change a local plan;
/// Apply sends it to the server, which checks it and raises the stats. The panel then shows the
/// server's values as they arrive.
/// </summary>
/// <remarks>
/// After Apply on a client, the point count updates a moment later, once the server's change arrives.
/// Points assigned in that moment are checked by the server too, so nothing can be spent twice.
/// </remarks>
public class AttributePoints : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PlayerStats stats;

    [Header("Buttons")]
    [SerializeField] private Button applyButton;
    [SerializeField] private Button resetButton;
    [Tooltip("Selected after applying, so a controller keeps a selection when the -/+ buttons hide.")]
    [SerializeField] private GameObject buttonToSelect;
    [Tooltip("Pulses on the Apply button while points are assigned but not applied. Optional.")]
    [SerializeField] private GameObject applyGlow;

    public UnityEvent OnStatsApplied;

    /// <summary>The plan or the player's points changed.</summary>
    public event Action PointsChanged;

    private readonly AttributeAllocation allocation = new AttributeAllocation();
    private readonly StatType[] statTypes = (StatType[])Enum.GetValues(typeof(StatType));
    private bool isReady;

    public int AvailablePoints => stats.AttributePoints.Value;
    public int RemainingPoints => allocation.GetRemaining(AvailablePoints);
    public bool IsSpending => AvailablePoints > 0 || allocation.TotalPending > 0;

    public int GetPending(StatType stat) => allocation.GetPending(stat);

    private void Awake()
    {
        isReady = stats != null && applyButton != null && resetButton != null;
        if (!isReady) Debug.LogError($"{name}: AttributePoints needs its PlayerStats, Apply button and Reset button.", this);
    }

    private void OnEnable()
    {
        if (!isReady) return;
        stats.AttributePoints.OnValueChanged += HandlePointsChanged;
        applyButton.onClick.AddListener(ApplyButton);
        resetButton.onClick.AddListener(ResetButton);
        RefreshButtons();
    }

    private void OnDisable()
    {
        if (!isReady) return;
        stats.AttributePoints.OnValueChanged -= HandlePointsChanged;
        applyButton.onClick.RemoveListener(ApplyButton);
        resetButton.onClick.RemoveListener(ResetButton);
    }

    public void AddPoint(StatDefinition definition)
    {
        if (!isReady || definition == null || !definition.CanSpendPoints) return;
        if (allocation.TryAdd(definition.Stat, AvailablePoints)) NotifyChanged();
    }

    public void RemovePoint(StatDefinition definition)
    {
        if (!isReady || definition == null) return;
        if (allocation.TryRemove(definition.Stat)) NotifyChanged();
    }

    public void ApplyButton()
    {
        if (!isReady || allocation.TotalPending == 0) return;

        foreach (StatType stat in statTypes)
        {
            int points = allocation.GetPending(stat);
            if (points > 0) stats.SpendAttributePoints(stat, points);
        }

        allocation.Clear();
        OnStatsApplied?.Invoke();
        if (buttonToSelect != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(buttonToSelect);
        NotifyChanged();
    }

    public void ResetButton()
    {
        if (!isReady || allocation.TotalPending == 0) return;
        allocation.Clear();
        NotifyChanged();
    }

    private void HandlePointsChanged(int oldValue, int newValue)
    {
        allocation.ClearIfOver(newValue);
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        RefreshButtons();
        PointsChanged?.Invoke();
    }

    private void RefreshButtons()
    {
        bool hasPending = allocation.TotalPending > 0;
        applyButton.interactable = hasPending;
        resetButton.interactable = hasPending;
        if (applyGlow != null && applyGlow.activeSelf != hasPending) applyGlow.SetActive(hasPending);
    }
}
