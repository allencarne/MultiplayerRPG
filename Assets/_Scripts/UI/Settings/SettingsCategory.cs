using System.Collections.Generic;
using UnityEngine;

/// <summary>One tab of the settings window, such as Audio: its sections of settings, in order.</summary>
[CreateAssetMenu(fileName = "Settings Category", menuName = "Scriptable Objects/UI/Settings/Category")]
public class SettingsCategory : ScriptableObject
{
    [SerializeField] private string displayName = "Category";
    [Tooltip("Shown on the tab, left of the name. Optional.")]
    [SerializeField] private Sprite icon;
    [SerializeField] private SettingsSection[] sections = new SettingsSection[0];

    public string DisplayName => displayName;
    public Sprite Icon => icon;
    public IReadOnlyList<SettingsSection> Sections => sections;
}
