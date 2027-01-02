using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The row of chat tabs, with a + button for a new tab while there's room for one.</summary>
public class ChatTabBar : MonoBehaviour
{
    [Tooltip("An inactive tab button that is copied for each tab.")]
    [SerializeField] private ChatTabButton tabTemplate;
    [SerializeField] private RectTransform tabParent;
    [SerializeField] private Button addButton;

    private readonly List<ChatTabButton> buttons = new List<ChatTabButton>();

    public event Action<int> TabPicked;
    public event Action<int> TabEditRequested;
    public event Action AddRequested;

    private void OnEnable()
    {
        if (addButton != null) addButton.onClick.AddListener(RequestAdd);
    }

    private void OnDisable()
    {
        if (addButton != null) addButton.onClick.RemoveListener(RequestAdd);
    }

    /// <param name="feed">Gives the tab colours from the UI theme.</param>
    public void Show(ChatTabSet tabs, ChatFeed feed)
    {
        if (tabs == null || feed == null || !HasParts()) return;
        while (buttons.Count < tabs.Tabs.Count) buttons.Add(CreateButton());

        ChatTabColors colors = feed.GetTabColors(tabs.ActiveIndex);
        for (int i = 0; i < buttons.Count; i++)
        {
            bool isUsed = i < tabs.Tabs.Count;
            if (buttons[i].gameObject.activeSelf != isUsed) buttons[i].gameObject.SetActive(isUsed);
            if (isUsed) buttons[i].Show(i, tabs.Tabs[i], colors);
        }
        if (addButton == null) return;
        addButton.gameObject.SetActive(tabs.CanAdd);
        addButton.transform.SetAsLastSibling();
    }

    private ChatTabButton CreateButton()
    {
        ChatTabButton button = Instantiate(tabTemplate, tabParent);
        button.Picked += index => TabPicked?.Invoke(index);
        button.EditRequested += index => TabEditRequested?.Invoke(index);
        return button;
    }

    private void RequestAdd() => AddRequested?.Invoke();

    private bool HasParts()
    {
        if (tabTemplate != null && tabParent != null) return true;
        Debug.LogWarning($"{name}: ChatTabBar needs a Tab Template and a Tab Parent.", this);
        return false;
    }
}
