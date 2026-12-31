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

    [Header("Colours")]
    [SerializeField] private Color openColor = new Color(1f, 0.93f, 0.74f);
    [SerializeField] private Color closedColor = new Color(0.86f, 0.8f, 0.7f);
    [SerializeField] private Color unreadColor = new Color(1f, 0.76f, 0.28f);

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

    public void Show(ChatTabSet tabs)
    {
        if (tabs == null || !HasParts()) return;
        while (buttons.Count < tabs.Tabs.Count) buttons.Add(CreateButton());

        ChatTabColors colors = new ChatTabColors(tabs.ActiveIndex, openColor, closedColor, unreadColor);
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
