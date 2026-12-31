using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The scrolling lines of one chat tab. It follows new messages while scrolled to the bottom; scrolled
/// up, it stays put and shows a "new messages" button that jumps back down.
/// </summary>
/// <remarks>Rows are reused: at most maxRows exist, and the oldest is recycled for the newest.</remarks>
public class ChatMessageList : MonoBehaviour
{
    private const float BottomTolerance = 0.01f;

    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform content;
    [Tooltip("An inactive row that is copied for each line.")]
    [SerializeField] private ChatMessageRow rowTemplate;
    [SerializeField, Min(10)] private int maxRows = 100;
    [Tooltip("Line text size at the Medium text size setting. The row template's ThemedText must not apply size.")]
    [SerializeField, Min(1f)] private float baseTextSize = 6f;

    [Header("New messages button (optional)")]
    [SerializeField] private Button newMessagesButton;
    [SerializeField] private TMP_Text newMessagesLabel;

    private readonly List<ChatMessageRow> rows = new List<ChatMessageRow>();
    private readonly Stack<ChatMessageRow> spareRows = new Stack<ChatMessageRow>();
    private ChatFeed feed;
    private ChatTab tab;
    private int unseenCount;
    private float textScale = 1f;

    /// <summary>A player's name was clicked in a line.</summary>
    public event Action<string> PlayerClicked;

    private void OnEnable()
    {
        if (scroll != null) scroll.onValueChanged.AddListener(HandleScrolled);
        if (newMessagesButton != null) newMessagesButton.onClick.AddListener(ScrollToBottom);
    }

    private void OnDisable()
    {
        if (scroll != null) scroll.onValueChanged.RemoveListener(HandleScrolled);
        if (newMessagesButton != null) newMessagesButton.onClick.RemoveListener(ScrollToBottom);
    }

    /// <summary>Shows a tab's messages from the feed's log, newest at the bottom.</summary>
    public void Show(ChatFeed chatFeed, ChatTab chatTab)
    {
        feed = chatFeed;
        tab = chatTab;
        ClearRows();
        if (feed == null || tab == null) return;

        ChatLog log = feed.Session.Log;
        for (int i = FirstShownIndex(log); i < log.Count; i++)
        {
            if (tab.Shows(log[i].Category)) AppendRow(log[i]);
        }
        ScrollToBottom();
    }

    /// <summary>Adds a new message if this tab shows it.</summary>
    public void Add(ChatMessage message)
    {
        if (tab == null || message == null || !tab.Shows(message.Category)) return;
        bool wasAtBottom = IsAtBottom();
        AppendRow(message);
        if (wasAtBottom || message.IsOutgoing) ScrollToBottom();
        else ShowUnseen(unseenCount + 1);
    }

    /// <summary>Redraws a message's line, after a repeat was counted on it.</summary>
    public void Refresh(ChatMessage message)
    {
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            if (rows[i].Message != message) continue;
            rows[i].Show(message, feed.Format(message));
            return;
        }
    }

    /// <summary>Redraws every line, after a setting that changes how lines read.</summary>
    public void RefreshAll()
    {
        foreach (ChatMessageRow row in rows) row.Show(row.Message, feed.Format(row.Message));
    }

    /// <summary>Resizes every line, such as 1.3 for large text.</summary>
    public void SetTextScale(float scale)
    {
        scale = Mathf.Max(0.1f, scale);
        if (Mathf.Approximately(scale, textScale)) return;
        textScale = scale;
        foreach (ChatMessageRow row in rows) row.SetTextSize(TextSize);
        if (IsAtBottom()) ScrollToBottom();
    }

    /// <summary>Takes away a message the log dropped.</summary>
    public void Remove(ChatMessage message)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Message != message) continue;
            Recycle(i);
            return;
        }
    }

    public void ClearRows()
    {
        for (int i = rows.Count - 1; i >= 0; i--) Recycle(i);
        ShowUnseen(0);
    }

    public void ScrollToBottom()
    {
        if (scroll == null || content == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        scroll.verticalNormalizedPosition = 0f;
        ShowUnseen(0);
    }

    // Starts late enough in the log that at most maxRows of this tab's messages are shown.
    private int FirstShownIndex(ChatLog log)
    {
        int shown = 0;
        for (int i = log.Count - 1; i >= 0; i--)
        {
            if (!tab.Shows(log[i].Category)) continue;
            if (++shown == maxRows) return i;
        }
        return 0;
    }

    private void AppendRow(ChatMessage message)
    {
        if (rowTemplate == null)
        {
            Debug.LogWarning($"{name}: ChatMessageList has no Row Template.", this);
            return;
        }
        if (rows.Count >= maxRows) Recycle(0);

        ChatMessageRow row = spareRows.Count > 0 ? spareRows.Pop() : CreateRow();
        row.transform.SetAsLastSibling();
        row.gameObject.SetActive(true);
        row.SetTextSize(TextSize);
        row.Show(message, feed.Format(message));
        rows.Add(row);
    }

    private float TextSize => baseTextSize * textScale;

    private ChatMessageRow CreateRow()
    {
        ChatMessageRow row = Instantiate(rowTemplate, content);
        row.LinkClicked += HandleLinkClicked;
        return row;
    }

    private void Recycle(int index)
    {
        ChatMessageRow row = rows[index];
        rows.RemoveAt(index);
        row.gameObject.SetActive(false);
        spareRows.Push(row);
    }

    private void HandleLinkClicked(string linkId)
    {
        string playerName = feed != null ? feed.ReadPlayerLink(linkId) : string.Empty;
        if (playerName.Length > 0) PlayerClicked?.Invoke(playerName);
    }

    private void HandleScrolled(Vector2 position)
    {
        if (unseenCount > 0 && IsAtBottom()) ShowUnseen(0);
    }

    private bool IsAtBottom()
    {
        if (scroll == null || content == null || scroll.viewport == null) return true;
        return content.rect.height <= scroll.viewport.rect.height || scroll.verticalNormalizedPosition <= BottomTolerance;
    }

    private void ShowUnseen(int count)
    {
        unseenCount = count;
        if (newMessagesButton == null) return;
        newMessagesButton.gameObject.SetActive(count > 0);
        if (count > 0 && newMessagesLabel != null) newMessagesLabel.text = count == 1 ? "1 new message" : count + " new messages";
    }
}
