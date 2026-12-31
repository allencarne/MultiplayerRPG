using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One category tab of the settings window: an optional icon, a name, and a mark while open.</summary>
public class SettingsTabUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text labelText;
    [Tooltip("Optional; hidden when the category has no icon.")]
    [SerializeField] private Image icon;
    [Tooltip("The line shown under the open tab.")]
    [SerializeField] private GameObject openMark;

    public event Action<SettingsTabUI> Clicked;

    public int Index { get; set; }

    public GameObject SelectableObject => button != null ? button.gameObject : gameObject;

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(HandleClicked);
        else Debug.LogError($"{name}: SettingsTabUI has no Button.", this);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(HandleClicked);
    }

    public void Show(SettingsCategory category)
    {
        if (labelText != null) labelText.text = category != null ? category.DisplayName : string.Empty;
        if (icon == null) return;
        icon.sprite = category != null ? category.Icon : null;
        icon.enabled = icon.sprite != null;
    }

    public void SetOpen(bool isOpen, Color openColor, Color closedColor)
    {
        if (labelText != null) labelText.color = isOpen ? openColor : closedColor;
        if (openMark != null && openMark.activeSelf != isOpen) openMark.SetActive(isOpen);
    }

    private void HandleClicked() => Clicked?.Invoke(this);
}
