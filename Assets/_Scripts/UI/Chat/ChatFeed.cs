using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The local player's chat, shared by the desktop and mobile chat windows. Game systems report
/// messages here (Post), the chat box sends typed lines here (Submit), and it keeps the player's tabs
/// saved on this computer.
/// </summary>
/// <remarks>
/// Online, what this player sends goes through the server (ChatRelay), which shows it to the players
/// who should get it, this one included. Offline, or with no relay, it only shows here.
/// </remarks>
public class ChatFeed : ThemedElement
{
    private const string TabsKey = "Chat_Tabs";
    private const string FallbackPlayerName = "You";

    [SerializeField] private ChatCategoryLibrary categories;
    [SerializeField] private ChatTabPreset defaultTabs;
    [Tooltip("The local player's stats, for the name on messages this player sends.")]
    [SerializeField] private PlayerStats playerStats;
    [Tooltip("Sends this player's messages through the server. Empty, or offline, and messages only show here.")]
    [SerializeField] private ChatRelay relay;
    [Tooltip("The oldest messages are dropped past this many.")]
    [SerializeField, Min(20)] private int logCapacity = 200;

    [Tooltip("The words the profanity filter masks.")]
    [SerializeField] private ChatWordList wordList;

    [Header("Lines (ChatSettingsBinder sets these from the Chat settings tab)")]
    [SerializeField] private bool showTimestamps = true;
    [SerializeField] private bool use24HourClock = true;
    [SerializeField] private bool showChannelNames = true;
    [SerializeField] private bool combineRepeats = true;
    [SerializeField] private bool filtersProfanity = true;
    [Tooltip("Whether this player sees chat bubbles over other players' heads (and their own).")]
    [SerializeField] private bool showsChatBubbles = true;

    private readonly ChatTextRules textRules = new ChatTextRules();
    private readonly ChatTabSaveFormat saveFormat = new ChatTabSaveFormat();
    // Used only if no UI theme is assigned.
    private readonly UIChatPalette fallbackChatColors = new UIChatPalette();
    private ChatLineFormatter formatter;
    private ChatWordFilter wordFilter;
    private ChatSession session;
    private bool hasWarnedNoRelay;

    /// <summary>Raised when tabs are added, removed, renamed or reset.</summary>
    public event Action TabsChanged;

    /// <summary>Raised when a setting changes how lines read, so windows redraw the lines they show.</summary>
    public event Action LinesChanged;

    /// <summary>Created on first use, so windows can use it whatever order Unity wakes them in.</summary>
    public ChatSession Session
    {
        get
        {
            if (session == null) CreateSession();
            return session;
        }
    }

    public ChatCategoryLibrary Categories => categories;

    /// <summary>Whether this player wants chat bubbles shown on their screen. Set from the Chat settings tab.</summary>
    public bool ShowsChatBubbles => showsChatBubbles;

    /// <summary>The name on messages this player sends, as other players see it.</summary>
    public string PlayerName
    {
        get
        {
            string playerName = playerStats != null ? playerStats.net_playerName.Value.ToString() : string.Empty;
            return string.IsNullOrWhiteSpace(playerName) ? FallbackPlayerName : playerName;
        }
    }

    private UIChatPalette ChatColors => Theme != null ? Theme.Chat : fallbackChatColors;

    /// <summary>The theme's colour for channels that can't be used yet.</summary>
    public Color ComingSoonColor => TextColor(UITextColorRole.Disabled);

    private void Awake()
    {
        if (session == null) CreateSession();
    }

    // Lines and tabs are drawn as text with colours baked in, so windows redraw them in the new colours.
    protected override void ApplyTheme(UITheme theme)
    {
        LinesChanged?.Invoke();
        TabsChanged?.Invoke();
    }

    /// <summary>Tab label colours: the open tab, the others, and their unread counts.</summary>
    public ChatTabColors GetTabColors(int openIndex)
    {
        return new ChatTabColors(openIndex, TextColor(UITextColorRole.Accent), TextColor(UITextColorRole.Secondary), TextColor(UITextColorRole.Caution));
    }

    private Color TextColor(UITextColorRole role) => Theme != null ? Theme.GetTextColor(role) : Color.white;

    /// <summary>Shows a message the game wrote, such as an error or a loot line. It may use rich text tags.</summary>
    public void Post(ChatCategory category, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Session.Receive(new ChatMessage(category, string.Empty, text, DateTime.Now));
    }

    /// <summary>Shows a message another player (or this one) sent, as the server passed it on.</summary>
    /// <param name="isOutgoing">True for this player's copy of a whisper they sent; playerName is then who it went to.</param>
    public void ReceivePlayerMessage(ChatCategory channel, string playerName, string text, bool isOutgoing)
    {
        // The server already cleaned it; cleaning again costs little and keeps the log safe whatever arrives.
        string cleanText = textRules.CleanPlayerText(text);
        string cleanName = textRules.CleanPlayerText(playerName, ChatServerRules.MaxNameLength);
        if (cleanText.Length == 0 || cleanName.Length == 0) return;
        Session.Receive(new ChatMessage(channel, cleanName, cleanText, DateTime.Now, isOutgoing));
    }

    /// <summary>The text with this player's profanity filter applied, if they have it on. For player text shown outside chat lines, such as chat bubbles.</summary>
    public string FilterWords(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (wordFilter == null) CreateSession();
        return filtersProfanity ? wordFilter.Mask(text) : text;
    }

    /// <summary>Shows why the server didn't pass a message on, such as an offline whisper target.</summary>
    public void ReceiveNotice(string text)
    {
        // It can repeat a name the player typed, so tags in it must show as typed.
        Post(ChatCategory.Error, textRules.EscapeRichText(textRules.CleanPlayerText(text)));
    }

    /// <summary>Acts on a line typed into a chat box: sends it, switches channel, clears, or shows help or an error.</summary>
    public void Submit(string line)
    {
        ChatCommand command = Session.Parse(line);
        switch (command.Kind)
        {
            case ChatCommandKind.Send: Send(command); break;
            case ChatCommandKind.SwitchChannel: SwitchChannel(command); break;
            case ChatCommandKind.Clear: Session.Log.Clear(); break;
            case ChatCommandKind.Help: Post(ChatCategory.System, BuildHelp()); break;
            case ChatCommandKind.Error: Post(ChatCategory.Error, textRules.EscapeRichText(command.Text)); break;
        }
    }

    /// <summary>The chat line's text for a message, coloured and formatted for the current settings.</summary>
    public string Format(ChatMessage message)
    {
        if (formatter == null) CreateSession();
        ChatLineOptions options = new ChatLineOptions(showTimestamps, use24HourClock, showChannelNames, ChatColors.Timestamp);
        return formatter.Format(message, StyleFor(message.Category), options, filtersProfanity ? wordFilter : null);
    }

    public void SetLineOptions(bool timestamps, bool twentyFourHourClock, bool channelNames, bool profanityFilter)
    {
        if (timestamps == showTimestamps && twentyFourHourClock == use24HourClock && channelNames == showChannelNames && profanityFilter == filtersProfanity) return;
        showTimestamps = timestamps;
        use24HourClock = twentyFourHourClock;
        showChannelNames = channelNames;
        filtersProfanity = profanityFilter;
        LinesChanged?.Invoke();
    }

    public void SetShowsChatBubbles(bool isOn) => showsChatBubbles = isOn;

    /// <summary>Whether a message repeating the last one soon after is counted on it, as (x2), instead of a new line.</summary>
    public void SetCombineRepeats(bool isOn)
    {
        combineRepeats = isOn;
        Session.Log.CombinesRepeats = isOn;
    }

    /// <summary>The player name in a clicked line's link, or empty if it isn't a player link.</summary>
    public string ReadPlayerLink(string linkId)
    {
        if (formatter == null) CreateSession();
        return formatter.ReadPlayerLink(linkId);
    }

    public ChatCategoryStyle StyleFor(ChatCategory category)
    {
        ChatCategoryDefinition definition = categories != null ? categories.Find(category) : null;
        Color color = ChatColors.GetChannelColor(category);
        return definition != null ? definition.GetStyle(color) : new ChatCategoryStyle(category.ToString(), color, category < ChatCategory.System);
    }

    /// <summary>Saves the tabs after an edit and tells the windows to redraw them.</summary>
    public void SaveTabs()
    {
        PlayerPrefs.SetString(TabsKey, saveFormat.Format(Session.Tabs.Tabs));
        PlayerPrefs.Save();
        TabsChanged?.Invoke();
    }

    /// <summary>Back to the default tabs (General, Combat, Social).</summary>
    public void ResetTabs()
    {
        PlayerPrefs.DeleteKey(TabsKey);
        Session.Tabs.ReplaceAll(CreateDefaultTabs());
        TabsChanged?.Invoke();
    }

    /// <summary>True for this player's own name, which shouldn't start a whisper when clicked.</summary>
    public bool IsOwnName(string playerName) => string.Equals(playerName, PlayerName, StringComparison.OrdinalIgnoreCase);

    private void CreateSession()
    {
        if (categories == null) Debug.LogWarning($"{name}: ChatFeed has no Chat Category Library, so channel commands like /s don't work.", this);
        ChatCommandParser parser = new ChatCommandParser(categories != null ? categories.BuildChannelCommands() : null);
        formatter = new ChatLineFormatter(textRules);
        wordFilter = new ChatWordFilter(wordList != null ? wordList.Words : null);
        session = new ChatSession(parser, logCapacity);
        session.Log.CombinesRepeats = combineRepeats;
        LoadTabs();
    }

    private void LoadTabs()
    {
        if (session.Tabs.ReplaceAll(saveFormat.Parse(PlayerPrefs.GetString(TabsKey, string.Empty)))) return;
        session.Tabs.ReplaceAll(CreateDefaultTabs());
    }

    private List<ChatTab> CreateDefaultTabs()
    {
        if (defaultTabs != null) return defaultTabs.CreateTabs(categories != null ? categories.Categories : null);
        Debug.LogWarning($"{name}: ChatFeed has no default tab preset, so chat starts with one empty General tab.", this);
        return new List<ChatTab> { new ChatTab("General") };
    }

    private void Send(ChatCommand command)
    {
        if (IsComingSoon(command.Channel)) return;
        string text = textRules.CleanPlayerText(command.Text);
        if (text.Length == 0) return;
        if (relay != null && relay.TrySend(command.Channel, command.Target, text)) return;
        WarnIfOnlineWithoutRelay();

        bool isWhisper = command.Channel == ChatCategory.Whisper;
        Session.Receive(new ChatMessage(command.Channel, isWhisper ? command.Target : PlayerName, text, DateTime.Now, isWhisper));
    }

    // Showing a message only here is right offline, but online it means a missing or unspawned relay,
    // and nobody else sees the message. Said once, so the Console isn't flooded.
    private void WarnIfOnlineWithoutRelay()
    {
        if (hasWarnedNoRelay || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;
        hasWarnedNoRelay = true;
        string reason = relay == null ? "its Relay field is empty" : "its ChatRelay isn't spawned or isn't this player's";
        Debug.LogWarning($"{name}: ChatFeed is online but {reason}, so messages only show on this screen.", this);
    }

    private void SwitchChannel(ChatCommand command)
    {
        if (!IsComingSoon(command.Channel)) Session.SetChannel(command.Channel, command.Target);
    }

    private bool IsComingSoon(ChatCategory channel)
    {
        ChatCategoryDefinition definition = categories != null ? categories.Find(channel) : null;
        if (definition == null || !definition.IsComingSoon) return false;
        Post(ChatCategory.Error, $"{definition.DisplayName} chat is coming soon.");
        return true;
    }

    private string BuildHelp()
    {
        StringBuilder help = new StringBuilder("Commands:");
        if (categories != null)
        {
            foreach (ChatCategoryDefinition definition in categories.Categories)
            {
                if (definition == null || !definition.IsPlayerChat || definition.IsComingSoon || definition.Commands.Count == 0) continue;
                help.Append("  /").Append(definition.Commands[0]).Append(' ').Append(definition.DisplayName);
            }
        }
        help.Append("  /w Name message  /r reply  /clear  /help");
        return help.ToString();
    }
}
