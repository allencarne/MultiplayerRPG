using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One setting: what it's called, what it does, how it's shown and its default. The settings window
/// builds a row from it; game code reads its value through SettingsStore. Adding a setting means making
/// one of these and putting it in a SettingsCategory.
/// </summary>
[CreateAssetMenu(fileName = "Setting", menuName = "Scriptable Objects/UI/Settings/Setting")]
public class SettingDefinition : ScriptableObject
{
    [Tooltip("Saved under this. Never change it once players have saved a value, or their value is lost.")]
    [SerializeField] private string key;
    [SerializeField] private string label = "Setting";
    [TextArea(2, 4)]
    [SerializeField] private string description;
    [SerializeField] private SettingKind kind = SettingKind.Toggle;

    [Header("Slider")]
    [SerializeField] private float minValue;
    [SerializeField] private float maxValue = 1f;
    [Tooltip("The slider snaps to multiples of this, counted from Min Value. 0 for no snapping.")]
    [Min(0f)]
    [SerializeField] private float step = 0.05f;
    [SerializeField] private float defaultValue = 1f;
    [Tooltip("How the value is shown, as a C# format such as {0:0%} (percent) or {0:0.0}x.")]
    [SerializeField] private string valueFormat = "{0:0%}";

    [Header("Toggle")]
    [SerializeField] private bool defaultOn = true;

    [Header("Choice")]
    [SerializeField] private string[] options = new string[0];
    [SerializeField] private int defaultChoice;

    [Header("Key binding")]
    [Tooltip("Shown on the binding's button until key binding is built.")]
    [SerializeField] private string bindingText;

    [Header("Action")]
    [Tooltip("The button's text, such as Reset.")]
    [SerializeField] private string actionText = "Reset";

    public string Key => key;
    public string Label => label;
    public string Description => description;
    public SettingKind Kind => kind;
    public float MinValue => minValue;
    public float MaxValue => maxValue;
    public float Step => step;
    public float DefaultValue => defaultValue;
    public string ValueFormat => valueFormat;
    public bool DefaultOn => defaultOn;
    public IReadOnlyList<string> Options => options;
    public int DefaultChoice => defaultChoice;
    public string BindingText => bindingText;
    public string ActionText => actionText;
}
