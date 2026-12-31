using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A few fixed sizes for a panel, stepped through with one button (Small, Medium, Large), for touch
/// screens where dragging a corner is fiddly. The choice is saved on this computer.
/// </summary>
/// <remarks>A 0 in a preset leaves that side alone, for a panel stretched to fill one direction.</remarks>
public class UISizePresets : MonoBehaviour
{
    private const string KeyPrefix = "UISizePreset_";

    [SerializeField] private RectTransform target;
    [Tooltip("Width and height of each preset. 0 keeps that side as it is.")]
    [SerializeField] private Vector2[] sizes = { new Vector2(130f, 74f), new Vector2(162f, 92f), new Vector2(220f, 124f) };
    [Tooltip("Shown on the label for each preset, such as S, M, L.")]
    [SerializeField] private string[] names = { "S", "M", "L" };
    [SerializeField, Min(0)] private int defaultIndex = 1;
    [Tooltip("Saved under this. Empty means the choice isn't saved.")]
    [SerializeField] private string saveKey;

    [Header("Optional")]
    [Tooltip("Steps to the next size each time it's pressed.")]
    [SerializeField] private Button cycleButton;
    [SerializeField] private TMP_Text label;

    private int index = -1;

    public event Action<int> Changed;

    public int Index => index;

    private void Awake()
    {
        if (target == null) Debug.LogWarning($"{name}: UISizePresets has no Target to resize.", this);
        Select(PlayerPrefs.GetInt(KeyPrefix + saveKey, defaultIndex), false);
    }

    private void OnEnable()
    {
        if (cycleButton != null) cycleButton.onClick.AddListener(Next);
    }

    private void OnDisable()
    {
        if (cycleButton != null) cycleButton.onClick.RemoveListener(Next);
    }

    public void Next() => Select(sizes.Length > 0 ? (index + 1) % sizes.Length : 0, true);

    public void ResetToDefault()
    {
        if (!string.IsNullOrEmpty(saveKey)) PlayerPrefs.DeleteKey(KeyPrefix + saveKey);
        Select(defaultIndex, false);
    }

    private void Select(int newIndex, bool isSaved)
    {
        if (sizes.Length == 0) return;
        index = Mathf.Clamp(newIndex, 0, sizes.Length - 1);
        Apply(sizes[index]);
        if (label != null) label.text = index < names.Length ? names[index] : (index + 1).ToString();
        if (isSaved && !string.IsNullOrEmpty(saveKey)) PlayerPrefs.SetInt(KeyPrefix + saveKey, index);
        Changed?.Invoke(index);
    }

    private void Apply(Vector2 size)
    {
        if (target == null) return;
        Vector2 current = target.sizeDelta;
        Vector2 next = new Vector2(size.x > 0f ? size.x : current.x, size.y > 0f ? size.y : current.y);
        target.anchoredPosition += new Vector2(KeepAnchoredSide(0, current.x, next.x), KeepAnchoredSide(1, current.y, next.y));
        target.sizeDelta = next;
    }

    // Grows away from the screen edge the panel is anchored to, whatever its pivot, so a minimap in a
    // corner stays in that corner instead of spreading off-screen.
    private float KeepAnchoredSide(int axis, float oldSize, float newSize)
    {
        if (!Mathf.Approximately(target.anchorMin[axis], target.anchorMax[axis])) return 0f; // Stretched: no fixed size on this side.
        return (target.anchorMin[axis] - target.pivot[axis]) * (oldSize - newSize);
    }
}
