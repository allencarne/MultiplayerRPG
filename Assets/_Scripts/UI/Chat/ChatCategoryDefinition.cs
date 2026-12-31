using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a chat category is called, its colour, and the commands that talk in it. The chat window,
/// the tab editor and the channel menu read these; adding a channel's look means editing one asset.
/// </summary>
[CreateAssetMenu(fileName = "ChatCategory", menuName = "Scriptable Objects/UI/Chat/Chat Category")]
public class ChatCategoryDefinition : ScriptableObject
{
    [SerializeField] private ChatCategory category;
    [SerializeField] private ChatCategoryGroup group;
    [Tooltip("Shown in the tab editor and the channel menu. Empty uses the category's name.")]
    [SerializeField] private string displayName;
    [Tooltip("Shown in brackets before each message, such as [World]. Empty uses the display name.")]
    [SerializeField] private string shortName;
    [SerializeField] private Color color = Color.white;
    [SerializeField, TextArea(2, 4)] private string description;

    [Header("Player chat")]
    [Tooltip("Typed after / to talk in this channel, such as s and say. Not case sensitive.")]
    [SerializeField] private string[] commands = new string[0];
    [Tooltip("Listed as 'coming soon' and can't be used yet, for channels whose system isn't built.")]
    [SerializeField] private bool isComingSoon;

    public ChatCategory Category => category;
    public ChatCategoryGroup Group => group;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? category.ToString() : displayName;
    public string ShortName => string.IsNullOrEmpty(shortName) ? DisplayName : shortName;
    public Color Color => color;
    public string Description => description;
    public IReadOnlyList<string> Commands => commands;
    public bool IsComingSoon => isComingSoon;
    public bool IsPlayerChat => group == ChatCategoryGroup.PlayerChat;
    public ChatCategoryStyle Style => new ChatCategoryStyle(ShortName, color, IsPlayerChat);
}
