using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One channel in the channel menu, in the channel's colour. Channels that are coming soon can't be picked.</summary>
public class ChatChannelOption : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;

    private ChatCategory channel;

    public event Action<ChatCategory> Picked;

    private void OnEnable()
    {
        if (button != null) button.onClick.AddListener(Pick);
    }

    private void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(Pick);
    }

    /// <param name="channelColor">The channel's colour in the UI theme.</param>
    /// <param name="comingSoonColor">The theme's colour for channels that can't be used yet.</param>
    public void Show(ChatCategoryDefinition definition, Color channelColor, Color comingSoonColor)
    {
        channel = definition.Category;
        if (button != null) button.interactable = !definition.IsComingSoon;
        if (label == null) return;
        label.text = definition.IsComingSoon ? definition.DisplayName + " (soon)" : definition.DisplayName;
        label.color = definition.IsComingSoon ? comingSoonColor : channelColor;
    }

    private void Pick() => Picked?.Invoke(channel);
}
