using System;
using UnityEngine;

/// <summary>The list of channels the chat box can talk in, opened from its channel button.</summary>
public class ChatChannelMenu : MonoBehaviour
{
    [Tooltip("An inactive option that is copied for each channel.")]
    [SerializeField] private ChatChannelOption optionTemplate;
    [SerializeField] private RectTransform optionParent;
    [SerializeField] private Color comingSoonColor = new Color(0.5f, 0.5f, 0.5f);

    private bool isBuilt;

    public event Action<ChatCategory> ChannelPicked;

    public bool IsOpen => gameObject.activeSelf;

    /// <summary>Makes one option per player chat channel in the library, once.</summary>
    public void Build(ChatCategoryLibrary categories)
    {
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
            option.Show(definition, comingSoonColor);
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
