using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One chat tab's button: its name, an unread count, and a line under it while open. Right-click, or
/// press and hold on a touch screen, to edit it.
/// </summary>
public class ChatTabButton : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
{
    private const int MaxUnreadShown = 9;
    private const float SidePadding = 8f;
    private const float HoldToEditSeconds = 0.6f;

    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [Tooltip("Shown while this tab is open.")]
    [SerializeField] private GameObject openMark;
    [SerializeField] private LayoutElement layout;

    private int index;
    private string shownName;
    private int shownUnread = -1;
    private bool wasOpen;
    private float pressedAt;

    public event Action<int> Picked;
    public event Action<int> EditRequested;

    private void OnEnable()
    {
        if (button != null) button.onClick.AddListener(Pick);
    }

    private void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(Pick);
    }

    /// <summary>Updates the button. Does nothing if nothing it shows has changed, so it's cheap to call per message.</summary>
    public void Show(int tabIndex, ChatTab tab, ChatTabColors colors)
    {
        index = tabIndex;
        bool isOpen = tabIndex == colors.OpenIndex;
        if (tab.Name == shownName && tab.UnreadCount == shownUnread && isOpen == wasOpen) return;
        shownName = tab.Name;
        shownUnread = tab.UnreadCount;
        wasOpen = isOpen;

        if (openMark != null) openMark.SetActive(isOpen);
        if (label == null) return;
        label.color = isOpen ? colors.Open : colors.Closed;
        label.text = shownUnread > 0 ? $"{shownName} <color=#{ColorUtility.ToHtmlStringRGB(colors.Unread)}>{UnreadText()}</color>" : shownName;
        if (layout != null) layout.preferredWidth = label.GetPreferredValues(label.text).x + SidePadding;
    }

    public void OnPointerDown(PointerEventData eventData) => pressedAt = Time.unscaledTime;

    // A long press also counts as a click, so the held tab opens as its editor does.
    public void OnPointerClick(PointerEventData eventData)
    {
        bool isRightClick = eventData.button == PointerEventData.InputButton.Right;
        bool isLongPress = eventData.button == PointerEventData.InputButton.Left && Time.unscaledTime - pressedAt >= HoldToEditSeconds;
        if (isRightClick || isLongPress) EditRequested?.Invoke(index);
    }

    private void Pick() => Picked?.Invoke(index);

    private string UnreadText() => shownUnread > MaxUnreadShown ? MaxUnreadShown + "+" : shownUnread.ToString();
}
