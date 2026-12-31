using System;
using UnityEngine;

/// <summary>
/// Reads and saves setting values. They belong to this computer, not to a character, so they're in
/// PlayerPrefs under "Setting_" + the setting's key. Game code that follows a setting references this
/// component, reads the value (GetFloat(uiScale)) and listens to SettingChanged.
/// </summary>
/// <remarks>Values are written as they change and saved to disk by Save(), which the settings window calls on close.</remarks>
public class SettingsStore : MonoBehaviour
{
    private const string KeyPrefix = "Setting_";

    private readonly SettingsRules rules = new SettingsRules();
    private bool hasUnsavedChanges;

    public event Action<SettingDefinition> SettingChanged;

    /// <summary>An Action setting's button was pressed. Game code that owns the action listens for its definition.</summary>
    public event Action<SettingDefinition> ActionTriggered;

    public void Trigger(SettingDefinition setting)
    {
        if (setting != null) ActionTriggered?.Invoke(setting);
    }

    public float GetFloat(SettingDefinition setting)
    {
        if (!IsUsable(setting)) return 0f;
        float value = PlayerPrefs.GetFloat(KeyFor(setting), setting.DefaultValue);
        return rules.SnapSlider(value, setting.MinValue, setting.MaxValue, setting.Step);
    }

    public bool GetBool(SettingDefinition setting)
    {
        if (!IsUsable(setting)) return false;
        return PlayerPrefs.GetInt(KeyFor(setting), setting.DefaultOn ? 1 : 0) != 0;
    }

    public int GetChoice(SettingDefinition setting)
    {
        if (!IsUsable(setting)) return 0;
        return rules.ClampChoice(PlayerPrefs.GetInt(KeyFor(setting), setting.DefaultChoice), setting.Options.Count);
    }

    public void SetFloat(SettingDefinition setting, float value)
    {
        if (!IsUsable(setting)) return;
        PlayerPrefs.SetFloat(KeyFor(setting), rules.SnapSlider(value, setting.MinValue, setting.MaxValue, setting.Step));
        Changed(setting);
    }

    public void SetBool(SettingDefinition setting, bool value)
    {
        if (!IsUsable(setting)) return;
        PlayerPrefs.SetInt(KeyFor(setting), value ? 1 : 0);
        Changed(setting);
    }

    public void SetChoice(SettingDefinition setting, int index)
    {
        if (!IsUsable(setting)) return;
        PlayerPrefs.SetInt(KeyFor(setting), rules.ClampChoice(index, setting.Options.Count));
        Changed(setting);
    }

    /// <summary>Forgets the saved value, so the setting reads its default again.</summary>
    public void ResetToDefault(SettingDefinition setting)
    {
        if (!IsUsable(setting)) return;
        PlayerPrefs.DeleteKey(KeyFor(setting));
        Changed(setting);
    }

    /// <summary>Writes changed values to disk. Not done on every change: a slider changes many times per drag.</summary>
    public void Save()
    {
        if (!hasUnsavedChanges) return;
        PlayerPrefs.Save();
        hasUnsavedChanges = false;
    }

    private void OnApplicationQuit() => Save();

    private void Changed(SettingDefinition setting)
    {
        hasUnsavedChanges = true;
        SettingChanged?.Invoke(setting);
    }

    private bool IsUsable(SettingDefinition setting)
    {
        if (setting != null && !string.IsNullOrEmpty(setting.Key)) return true;
        Debug.LogWarning($"{name}: a setting {(setting != null ? $"'{setting.name}' has no key" : "is missing")}, so it isn't read or saved.", this);
        return false;
    }

    private string KeyFor(SettingDefinition setting) => KeyPrefix + setting.Key;
}
