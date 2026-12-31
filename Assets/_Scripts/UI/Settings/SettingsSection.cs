using System.Collections.Generic;
using UnityEngine;

/// <summary>A titled group of settings within a category, such as "Nameplates".</summary>
[System.Serializable]
public class SettingsSection
{
    [SerializeField] private string title;
    [SerializeField] private SettingDefinition[] settings = new SettingDefinition[0];

    public string Title => title;
    public IReadOnlyList<SettingDefinition> Settings => settings;
}
