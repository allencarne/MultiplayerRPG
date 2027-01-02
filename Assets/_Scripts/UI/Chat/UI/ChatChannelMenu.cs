using System;
using UnityEngine;

/// <summary>The list of channels the chat box can talk in, opened from its channel button.</summary>
public class ChatChannelMenu : MonoBehaviour
{
    [Tooltip("An inactive option that is copied for each channel.")]
    [SerializeField] private ChatChannelOption optionTemplate;
    [SerializeField] private RectTransform optionParent;

    private bool isBuilt;

    public event Action<ChatCategory> ChannelPicked;

    public bool IsOpen => gameObject.activeSelf;

    /// <summary>Makes one option per player chat channel in the feed's library, once, in the feed's theme colours.</summary>
    public void Build(ChatFeed feed)
    {
        ChatCategoryLibrary categories = feed != null ? feed.Categories : null;
        if (isBuilt || categories == null) return;
        if (optionTemplate == null || optionParent == null)
        {
            Debug.LogWarning($"{name}: ChatChannelMenu needs an Option Template and an Option Parent.", this);
            return;
        }
        foreach (ChatCategoryDefinition definition in categories.Categories)
        {
            if (definition == null || !definition.IsPlayerChat) continue;
            ChatChannelOption option = Instantiate(optionTemplate, optionParent);
            option.gameObject.SetActive(true);
            option.Show(definition, feed.StyleFor(definition.Category).Color, feed.ComingSoonColor);
            option.Picked += Pick;
        }
        isBuilt = true;
    }

    public void Toggle() => gameObject.SetActive(!gameObject.activeSelf);

    public void Close() => gameObject.SetActive(false);

    private void Pick(ChatCategory channel)
    {
        Close();
        ChannelPicked?.Invoke(channel);
    }
}
