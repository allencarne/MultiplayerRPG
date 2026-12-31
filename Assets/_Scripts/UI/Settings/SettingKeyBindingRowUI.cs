using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A key binding row: the action and a button showing its key. A placeholder until rebinding is built;
/// the button does nothing yet and nothing is saved.
/// </summary>
public class SettingKeyBindingRowUI : SettingRowUI
{
    [SerializeField] private Button bindingButton;
    [SerializeField] private TMP_Text bindingText;

    public override GameObject SelectableObject => bindingButton != null ? bindingButton.gameObject : gameObject;

    public override void ShowValue()
    {
        if (bindingText != null) bindingText.text = Definition != null ? Definition.BindingText : string.Empty;
    }
}
