using System;
using TMPro;
using UnityEngine;

/// <summary>
/// One row of the settings window: a label and the control for one setting. Each kind of setting has
/// its own row (slider, toggle, choice, key binding) that shows and changes the value through SettingsStore.
/// </summary>
public abstract class SettingRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text labelText;
    [Tooltip("The row itself and its control, so both the mouse and a controller show the description.")]
    [SerializeField] private SettingHoverTarget[] hoverTargets = new SettingHoverTarget[0];

    public event Action<SettingRowUI> Hovered;

    public SettingDefinition Definition { get; private set; }

    protected SettingsStore Store { get; private set; }
    protected SettingsRules Rules { get; private set; }

    protected virtual void Awake()
    {
        foreach (SettingHoverTarget target in hoverTargets)
        {
            if (target != null) target.Hovered += HandleHovered;
        }
    }

    protected virtual void OnDestroy()
    {
        foreach (SettingHoverTarget target in hoverTargets)
        {
            if (target != null) target.Hovered -= HandleHovered;
        }
    }

    public void Bind(SettingDefinition definition, SettingsStore store, SettingsRules rules)
    {
        Definition = definition;
        Store = store;
        Rules = rules;
        if (labelText != null) labelText.text = definition != null ? definition.Label : string.Empty;
        ShowValue();
    }

    /// <summary>Shows the saved value without raising the control's change event.</summary>
    public abstract void ShowValue();

    /// <summary>The control a controller selects on this row.</summary>
    public abstract GameObject SelectableObject { get; }

    protected bool CanChange => Definition != null && Store != null;

    private void HandleHovered() => Hovered?.Invoke(this);
}
