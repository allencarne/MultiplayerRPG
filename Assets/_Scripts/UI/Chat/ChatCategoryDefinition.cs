using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a chat category is called and the commands that talk in it. The chat window, the tab editor
/// and the channel menu read these. Its colour lives in the UI theme's Chat palette.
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
    public string Description => description;
    public IReadOnlyList<string> Commands => commands;
    public bool IsComingSoon => isComingSoon;
    public bool IsPlayerChat => group == ChatCategoryGroup.PlayerChat;

    /// <param name="color">The channel's colour, from the UI theme's Chat palette (ChatFeed.StyleFor passes it).</param>
    public ChatCategoryStyle GetStyle(Color color) => new ChatCategoryStyle(ShortName, color, IsPlayerChat);
}
