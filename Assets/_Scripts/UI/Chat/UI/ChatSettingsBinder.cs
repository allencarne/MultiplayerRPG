using UnityEngine;

/// <summary>
/// Applies the Settings panel's Chat tab to the chat: how lines read (timestamps, clock, channel names,
/// profanity filter), combining repeats, text size, background opacity, fading when idle, and the
/// Reset Size button. It reads values from SettingsStore and follows them as they change.
/// </summary>
public class ChatSettingsBinder : MonoBehaviour
{
    [SerializeField] private SettingsStore store;
    [SerializeField] private ChatFeed feed;
    [Tooltip("Every chat window: the desktop one and the mobile panel.")]
    [SerializeField] private ChatWindow[] windows = new ChatWindow[0];
    [Tooltip("Every faded chat part: the desktop window, the mobile preview and the mobile panel.")]
    [SerializeField] private ChatIdleFade[] fades = new ChatIdleFade[0];

    [Header("Settings")]
    [SerializeField] private SettingDefinition timestamps;
    [SerializeField] private SettingDefinition twentyFourHourClock;
    [SerializeField] private SettingDefinition channelNames;
    [SerializeField] private SettingDefinition profanityFilter;
    [SerializeField] private SettingDefinition combineRepeats;
    [Tooltip("A choice; each option's scale is in Text Scales, in order.")]
    [SerializeField] private SettingDefinition textSize;
    [SerializeField] private SettingDefinition opacity;
    [SerializeField] private SettingDefinition idleFade;
    [SerializeField] private SettingDefinition idleFadeDelay;
    [SerializeField] private SettingDefinition resetSize;
    [SerializeField] private SettingDefinition chatBubbles;
    [Tooltip("Text size per Text Size option: Small, Medium, Large.")]
    [SerializeField] private float[] textScales = { 0.85f, 1f, 1.3f };

    private void OnEnable()
    {
        if (store == null || feed == null)
        {
            Debug.LogError($"{name}: ChatSettingsBinder needs a SettingsStore and a ChatFeed, so chat settings don't apply.", this);
            return;
        }
        store.SettingChanged += HandleSettingChanged;
        store.ActionTriggered += HandleActionTriggered;
        ApplyAll();
    }

    private void OnDisable()
    {
        if (store == null) return;
        store.SettingChanged -= HandleSettingChanged;
        store.ActionTriggered -= HandleActionTriggered;
    }

    // The store reports every setting, including volume sliders while they're dragged; only chat ones matter here.
    private void HandleSettingChanged(SettingDefinition setting)
    {
        if (IsChatSetting(setting)) ApplyAll();
    }

    private bool IsChatSetting(SettingDefinition setting)
    {
        return setting != null && (setting == timestamps || setting == twentyFourHourClock || setting == channelNames || setting == profanityFilter
            || setting == combineRepeats || setting == textSize || setting == opacity || setting == idleFade || setting == idleFadeDelay
            || setting == chatBubbles);
    }

    private void HandleActionTriggered(SettingDefinition setting)
    {
        if (setting == null || setting != resetSize) return;
        foreach (ChatWindow window in windows)
        {
            if (window != null) window.ResetSize();
        }
    }

    private void ApplyAll()
    {
        feed.SetLineOptions(ReadBool(timestamps, false), ReadBool(twentyFourHourClock, true), ReadBool(channelNames, true), ReadBool(profanityFilter, true));
        feed.SetCombineRepeats(ReadBool(combineRepeats, true));
        feed.SetShowsChatBubbles(ReadBool(chatBubbles, true));

        float scale = TextScale();
        foreach (ChatWindow window in windows)
        {
            if (window != null) window.SetTextScale(scale);
        }

        float backgroundOpacity = ReadFloat(opacity, 0.75f);
        bool isFading = ReadBool(idleFade, true);
        float delay = ReadFloat(idleFadeDelay, 15f);
        foreach (ChatIdleFade fade in fades)
        {
            if (fade == null) continue;
            fade.SetOpacity(backgroundOpacity);
            fade.SetIdleFade(isFading, delay);
        }
    }

    private float TextScale()
    {
        if (textSize == null || textScales.Length == 0) return 1f;
        return textScales[Mathf.Clamp(store.GetChoice(textSize), 0, textScales.Length - 1)];
    }

    private bool ReadBool(SettingDefinition setting, bool fallback) => setting != null ? store.GetBool(setting) : fallback;

    private float ReadFloat(SettingDefinition setting, float fallback) => setting != null ? store.GetFloat(setting) : fallback;
}
