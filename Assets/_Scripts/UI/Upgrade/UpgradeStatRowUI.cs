using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One stat in the upgrade window: its name, current value, the value after the staged points, and
/// the buttons that add or take back a point. Tells the panel which button was pressed.
/// </summary>
public class UpgradeStatRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text statText;
    [SerializeField] private TMP_Text valueText;
    [Tooltip("The value after the staged points, such as '> 15'. Empty while nothing is staged on this stat.")]
    [SerializeField] private TMP_Text previewText;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button minusButton;

    public event Action<UpgradeStatRowUI> PlusPressed;
    public event Action<UpgradeStatRowUI> MinusPressed;

    /// <summary>Which of the item's stats this row shows.</summary>
    public int Index { get; set; }

    private void Awake()
    {
        if (plusButton != null) plusButton.onClick.AddListener(HandlePlus);
        if (minusButton != null) minusButton.onClick.AddListener(HandleMinus);
        if (statText == null || valueText == null || plusButton == null || minusButton == null)
            Debug.LogError($"{name}: UpgradeStatRowUI is missing a text or button.", this);
    }

    private void OnDestroy()
    {
        if (plusButton != null) plusButton.onClick.RemoveListener(HandlePlus);
        if (minusButton != null) minusButton.onClick.RemoveListener(HandleMinus);
    }

    public void Show(string stat, string value, string preview, Color previewColor)
    {
        if (statText != null) statText.text = stat;
        if (valueText != null) valueText.text = value;
        if (previewText == null) return;
        previewText.text = preview;
        previewText.color = previewColor;
    }

    public void SetButtons(bool canAdd, bool canTakeBack)
    {
        if (plusButton != null) plusButton.interactable = canAdd;
        if (minusButton != null) minusButton.interactable = canTakeBack;
    }

    private void HandlePlus() => PlusPressed?.Invoke(this);
    private void HandleMinus() => MinusPressed?.Invoke(this);
}
