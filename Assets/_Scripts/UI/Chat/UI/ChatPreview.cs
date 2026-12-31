using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The mobile chat while it's closed: the newest lines of the open tab, one per row, and a badge
/// counting whispers that arrived since. Tapping it opens the chat.
/// </summary>
public class ChatPreview : MonoBehaviour
{
    private const int MaxBadgeShown = 9;

    [SerializeField] private ChatFeed feed;
    [Tooltip("Newest at the bottom. One line each; a long line is cut short.")]
    [SerializeField] private TMP_Text[] lines = new TMP_Text[0];
    [SerializeField] private Button openButton;
    [Tooltip("Optional: woken by each new message, so the background comes back behind it.")]
    [SerializeField] private ChatIdleFade fade;

    [Header("Whisper badge (optional)")]
    [SerializeField] private GameObject badge;
    [SerializeField] private TMP_Text badgeLabel;

    private ChatSession session;
    private int unreadWhispers;

    public event Action OpenRequested;

    private void OnEnable()
    {
        if (openButton != null) openButton.onClick.AddListener(RequestOpen);
        if (feed == null)
        {
            Debug.LogError($"{name}: ChatPreview has no ChatFeed to show.", this);
            return;
        }
        session = feed.Session;
        session.Log.MessageAdded += HandleMessageAdded;
        session.Log.MessageRepeated += HandleChanged;
        session.Log.Cleared += Refresh;
        feed.LinesChanged += Refresh;
        ShowBadge(0);
        Refresh();
    }

    private void OnDisable()
    {
        if (openButton != null) openButton.onClick.RemoveListener(RequestOpen);
        if (session == null) return;
        session.Log.MessageAdded -= HandleMessageAdded;
        session.Log.MessageRepeated -= HandleChanged;
        session.Log.Cleared -= Refresh;
        feed.LinesChanged -= Refresh;
        session = null;
    }

    private void HandleMessageAdded(ChatMessage message)
    {
        if (message.Category == ChatCategory.Whisper && !message.IsOutgoing) ShowBadge(unreadWhispers + 1);
        if (fade != null) fade.Wake();
        Refresh();
    }

    private void HandleChanged(ChatMessage message) => Refresh();

    // Fills the rows from the bottom up with the newest messages the open tab shows.
    private void Refresh()
    {
        ChatTab tab = session.Tabs.Active;
        ChatLog log = session.Log;
        int row = lines.Length - 1;
        for (int i = log.Count - 1; i >= 0 && row >= 0; i--)
        {
            if (tab != null && !tab.Shows(log[i].Category)) continue;
            if (lines[row] != null) lines[row].text = feed.Format(log[i]);
            row--;
        }
        for (; row >= 0; row--)
        {
            if (lines[row] != null) lines[row].text = string.Empty;
        }
    }

    private void ShowBadge(int count)
    {
        unreadWhispers = count;
        if (badge != null) badge.SetActive(count > 0);
        if (badgeLabel != null && count > 0) badgeLabel.text = count > MaxBadgeShown ? MaxBadgeShown + "+" : count.ToString();
    }

    private void RequestOpen() => OpenRequested?.Invoke();
}
