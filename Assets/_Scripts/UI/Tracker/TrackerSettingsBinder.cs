using UnityEngine;

/// <summary>
/// Applies the Settings panel's quest tracker options to both HUD trackers: whether their background
/// fades a while after the tracker last changed, and how long it waits. Reads values from SettingsStore
/// and follows them as they change, like ChatSettingsBinder does for the chat.
/// </summary>
public class TrackerSettingsBinder : MonoBehaviour
{
    [SerializeField] private SettingsStore store;
    [Tooltip("The background fade of every tracker: the desktop HUD's and the mobile HUD's.")]
    [SerializeField] private ChatIdleFade[] fades = new ChatIdleFade[0];

    [Header("Settings")]
    [SerializeField] private SettingDefinition backgroundFade;
    [SerializeField] private SettingDefinition backgroundFadeDelay;

    private void OnEnable()
    {
        if (store == null)
        {
            Debug.LogError($"{name}: TrackerSettingsBinder needs a SettingsStore, so tracker settings don't apply.", this);
            return;
        }
        store.SettingChanged += HandleSettingChanged;
        ApplyAll();
    }

    private void OnDisable()
    {
        if (store != null) store.SettingChanged -= HandleSettingChanged;
    }

    // The store reports every setting, including volume sliders while they're dragged; only these two matter here.
    private void HandleSettingChanged(SettingDefinition setting)
    {
        if (setting != null && (setting == backgroundFade || setting == backgroundFadeDelay)) ApplyAll();
    }

    private void ApplyAll()
    {
        bool isFading = backgroundFade != null ? store.GetBool(backgroundFade) : true;
        float delay = backgroundFadeDelay != null ? store.GetFloat(backgroundFadeDelay) : 5f;
        foreach (ChatIdleFade fade in fades)
        {
            if (fade != null) fade.SetIdleFade(isFading, delay);
        }
    }
}
