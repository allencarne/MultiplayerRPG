using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A checkbox in the tab editor for one chat category, labelled in the category's colour.</summary>
public class ChatCategoryToggleRow : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private TMP_Text label;

    public ChatCategory Category { get; private set; }

    public bool IsOn
    {
        get => toggle != null && toggle.isOn;
        set
        {
            if (toggle != null) toggle.SetIsOnWithoutNotify(value);
        }
    }

    /// <param name="channelColor">The category's colour in the UI theme.</param>
    /// <param name="comingSoonColor">The theme's colour for the "soon" note.</param>
    public void Show(ChatCategoryDefinition definition, Color channelColor, Color comingSoonColor)
    {
        Category = definition.Category;
        if (label == null) return;
        // Coming-soon channels can still be ticked, so a tab is ready for them when they arrive.
        label.text = definition.IsComingSoon
            ? $"{definition.DisplayName} <color=#{ColorUtility.ToHtmlStringRGB(comingSoonColor)}>soon</color>"
            : definition.DisplayName;
        label.color = channelColor;
    }
}
