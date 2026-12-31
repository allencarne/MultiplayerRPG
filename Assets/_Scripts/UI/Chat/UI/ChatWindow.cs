using UnityEngine;

/// <summary>
/// The desktop chat window: connects its tab bar, message list, chat box, channel menu and tab editor
/// to the player's ChatFeed. It holds no chat state of its own, so it can be hidden and shown freely.
/// </summary>
public class ChatWindow : MonoBehaviour
{
    private const string WhisperCommand = "/w ";
    private const string OutgoingWhisperPrefix = "To ";

    [SerializeField] private ChatFeed feed;

    [Header("Parts")]
    [SerializeField] private ChatTabBar tabBar;
    [SerializeField] private ChatMessageList messages;
    [SerializeField] private ChatInputBox input;
    [SerializeField] private ChatChannelMenu channelMenu;
    [SerializeField] private ChatTabEditor tabEditor;

    [Header("Size (optional, for Reset Size)")]
    [SerializeField] private UIResizeHandle resizeHandle;
    [SerializeField] private UISizePresets sizePresets;

    private ChatSession session;

    public void SetTextScale(float scale)
    {
        if (messages != null) messages.SetTextScale(scale);
    }

    /// <summary>Back to the default size: the drag size on desktop, the medium preset on mobile.</summary>
    public void ResetSize()
    {
        if (resizeHandle != null) resizeHandle.ResetSize();
        if (sizePresets != null) sizePresets.ResetToDefault();
    }

    private void OnEnable()
    {
        if (feed == null)
        {
            Debug.LogError($"{name}: ChatWindow has no ChatFeed to show.", this);
            return;
        }
        session = feed.Session;
        ListenToFeed(true);
        ListenToParts(true);
        if (channelMenu != null) channelMenu.Build(feed.Categories);
        if (tabEditor != null) tabEditor.Build(feed);
        ShowEverything();
    }

    private void OnDisable()
    {
        if (session == null) return;
        ListenToFeed(false);
        ListenToParts(false);
        session = null;
    }

    private void ListenToFeed(bool isListening)
    {
        ChatLog log = session.Log;
        if (isListening)
        {
            log.MessageAdded += HandleMessageAdded;
            log.MessageRepeated += HandleMessageRepeated;
            log.MessageDropped += HandleMessageDropped;
            log.Cleared += HandleCleared;
            session.ChannelChanged += ShowChannel;
            feed.TabsChanged += ShowEverything;
            feed.LinesChanged += RedrawLines;
            return;
        }
        log.MessageAdded -= HandleMessageAdded;
        log.MessageRepeated -= HandleMessageRepeated;
        log.MessageDropped -= HandleMessageDropped;
        log.Cleared -= HandleCleared;
        session.ChannelChanged -= ShowChannel;
        feed.TabsChanged -= ShowEverything;
        feed.LinesChanged -= RedrawLines;
    }

    private void RedrawLines()
    {
        if (messages != null) messages.RefreshAll();
    }

    private void ListenToParts(bool isListening)
    {
        if (isListening)
        {
            if (tabBar != null) { tabBar.TabPicked += PickTab; tabBar.TabEditRequested += EditTab; tabBar.AddRequested += AddTab; }
            if (messages != null) messages.PlayerClicked += WhisperPlayer;
            if (input != null) { input.Submitted += feed.Submit; input.ChannelButtonClicked += ToggleChannelMenu; }
            if (channelMenu != null) channelMenu.ChannelPicked += PickChannel;
            return;
        }
        if (tabBar != null) { tabBar.TabPicked -= PickTab; tabBar.TabEditRequested -= EditTab; tabBar.AddRequested -= AddTab; }
        if (messages != null) messages.PlayerClicked -= WhisperPlayer;
        if (input != null) { input.Submitted -= feed.Submit; input.ChannelButtonClicked -= ToggleChannelMenu; }
        if (channelMenu != null) channelMenu.ChannelPicked -= PickChannel;
    }

    private void ShowEverything()
    {
        ShowTabs();
        if (messages != null) messages.Show(feed, session.Tabs.Active);
        ShowChannel();
    }

    private void ShowTabs()
    {
        if (tabBar != null) tabBar.Show(session.Tabs);
    }

    private void ShowChannel()
    {
        if (input == null) return;
        ChatCategoryStyle style = feed.StyleFor(session.Channel);
        bool isWhisper = session.Channel == ChatCategory.Whisper && session.WhisperTarget.Length > 0;
        input.ShowChannel(isWhisper ? OutgoingWhisperPrefix + session.WhisperTarget : style.ShortName, style.Color);
    }

    private void HandleMessageAdded(ChatMessage message)
    {
        if (messages != null) messages.Add(message);
        ShowTabs(); // Unread counts on other tabs may have gone up.
    }

    private void HandleMessageRepeated(ChatMessage message)
    {
        if (messages != null) messages.Refresh(message);
    }

    private void HandleMessageDropped(ChatMessage message)
    {
        if (messages != null) messages.Remove(message);
    }

    private void HandleCleared()
    {
        if (messages != null) messages.ClearRows();
    }

    private void PickTab(int index)
    {
        session.Tabs.Select(index);
        ShowTabs();
        if (messages != null) messages.Show(feed, session.Tabs.Active);
    }

    private void EditTab(int index)
    {
        if (tabEditor != null) tabEditor.OpenEdit(index);
    }

    private void AddTab()
    {
        if (tabEditor != null) tabEditor.OpenNew();
    }

    private void ToggleChannelMenu()
    {
        if (channelMenu != null) channelMenu.Toggle();
    }

    // Whisper needs a name, so it starts the command and lets the player type who.
    private void PickChannel(ChatCategory channel)
    {
        if (channel == ChatCategory.Whisper && input != null) input.Open(WhisperCommand);
        else session.SetChannel(channel);
    }

    private void WhisperPlayer(string playerName)
    {
        if (input == null || feed.IsOwnName(playerName)) return;
        string target = playerName.IndexOf(' ') >= 0 ? "\"" + playerName + "\"" : playerName;
        input.Open(WhisperCommand + target + " ");
    }
}
