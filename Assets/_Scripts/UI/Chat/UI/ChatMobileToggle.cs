using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Switches the mobile chat between its closed preview and the open chat panel. It starts closed,
/// so the chat only covers the screen when the player asks for it.
/// </summary>
public class ChatMobileToggle : MonoBehaviour
{
    [SerializeField] private ChatPreview preview;
    [Tooltip("The open chat: a ChatWindow laid out for touch.")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        if (preview == null || panel == null)
        {
            Debug.LogError($"{name}: ChatMobileToggle needs a Preview and a Panel.", this);
            enabled = false;
            return;
        }
        ShowOpen(false);
    }

    private void OnEnable()
    {
        if (preview != null) preview.OpenRequested += Open;
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        if (preview != null) preview.OpenRequested -= Open;
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
    }

    public void Open() => ShowOpen(true);

    public void Close() => ShowOpen(false);

    private void ShowOpen(bool isOpen)
    {
        if (preview == null || panel == null) return;
        panel.SetActive(isOpen);
        preview.gameObject.SetActive(!isOpen);
        if (isOpen) transform.SetAsLastSibling(); // Drawn over the rest of the HUD.
    }
}
