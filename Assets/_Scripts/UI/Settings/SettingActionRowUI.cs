using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A settings row with a button that does something once, such as resetting the chat's size.</summary>
public class SettingActionRowUI : SettingRowUI
{
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionText;

    protected override void Awake()
    {
        base.Awake();
        if (actionButton != null) actionButton.onClick.AddListener(HandleClicked);
        else Debug.LogError($"{name}: SettingActionRowUI has no Button.", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (actionButton != null) actionButton.onClick.RemoveListener(HandleClicked);
    }

    public override GameObject SelectableObject => actionButton != null ? actionButton.gameObject : gameObject;

    public override void ShowValue()
    {
        if (actionText != null) actionText.text = Definition != null ? Definition.ActionText : string.Empty;
    }

    private void HandleClicked()
    {
        if (CanChange) Store.Trigger(Definition);
    }
}
