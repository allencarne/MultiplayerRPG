using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The window for making or editing a chat tab: its name and a checkbox per category, chat channels
/// in one column and game messages in the other. Saving writes the tabs to this computer.
/// </summary>
public class ChatTabEditor : MonoBehaviour
{
    private const int NewTab = -1;

    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_InputField nameField;
    [Tooltip("An inactive row that is copied for each category.")]
    [SerializeField] private ChatCategoryToggleRow rowTemplate;
    [SerializeField] private RectTransform channelList;
    [SerializeField] private RectTransform messageList;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Color comingSoonColor = new Color(0.5f, 0.5f, 0.5f);

    private readonly List<ChatCategoryToggleRow> rows = new List<ChatCategoryToggleRow>();
    private ChatFeed feed;
    private int editingIndex = NewTab;

    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        if (nameField != null) nameField.characterLimit = ChatTab.MaxNameLength;
    }

    private void OnEnable()
    {
        Listen(saveButton, Save);
        Listen(deleteButton, Delete);
        Listen(closeButton, Close);
    }

    private void OnDisable()
    {
        StopListening(saveButton, Save);
        StopListening(deleteButton, Delete);
        StopListening(closeButton, Close);
    }

    /// <summary>Makes a checkbox per category in the feed's library, once.</summary>
    public void Build(ChatFeed chatFeed)
    {
        feed = chatFeed;
        if (rows.Count > 0 || feed == null || feed.Categories == null) return;
        if (rowTemplate == null || channelList == null || messageList == null)
        {
            Debug.LogWarning($"{name}: ChatTabEditor needs a Row Template, a Channel List and a Message List.", this);
            return;
        }
        foreach (ChatCategoryDefinition definition in feed.Categories.Categories)
        {
            if (definition == null) continue;
            ChatCategoryToggleRow row = Instantiate(rowTemplate, definition.IsPlayerChat ? channelList : messageList);
            row.gameObject.SetActive(true);
            row.Show(definition, comingSoonColor);
            rows.Add(row);
        }
    }

    public void OpenNew()
    {
        if (feed == null || !feed.Session.Tabs.CanAdd) return;
        editingIndex = NewTab;
        Open("New Tab", "New Tab", null);
    }

    public void OpenEdit(int tabIndex)
    {
        if (feed == null || tabIndex < 0 || tabIndex >= feed.Session.Tabs.Tabs.Count) return;
        editingIndex = tabIndex;
        ChatTab tab = feed.Session.Tabs.Tabs[tabIndex];
        Open("Edit Tab", tab.Name, tab);
    }

    public void Close() => gameObject.SetActive(false);

    private void Open(string heading, string tabName, ChatTab tab)
    {
        if (title != null) title.text = heading;
        if (nameField != null) nameField.text = tabName;
        foreach (ChatCategoryToggleRow row in rows) row.IsOn = tab != null && tab.Shows(row.Category);
        if (deleteButton != null) deleteButton.interactable = tab != null && feed.Session.Tabs.CanRemove;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    private void Save()
    {
        ChatTabSet tabs = feed.Session.Tabs;
        ChatTab tab = editingIndex == NewTab ? new ChatTab(ChatTab.DefaultName) : tabs.Tabs[editingIndex];
        tab.Rename(nameField != null ? nameField.text : tab.Name);
        foreach (ChatCategoryToggleRow row in rows) tab.SetShown(row.Category, row.IsOn);

        if (editingIndex == NewTab && tabs.Add(tab)) tabs.Select(tabs.Tabs.Count - 1);
        feed.SaveTabs();
        Close();
    }

    private void Delete()
    {
        if (editingIndex != NewTab && feed.Session.Tabs.Remove(editingIndex)) feed.SaveTabs();
        Close();
    }

    private void Listen(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private void StopListening(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.RemoveListener(action);
    }
}
