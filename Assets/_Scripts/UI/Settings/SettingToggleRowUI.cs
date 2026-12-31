using UnityEngine;
using UnityEngine.UI;

/// <summary>A settings row with an on / off toggle.</summary>
public class SettingToggleRowUI : SettingRowUI
{
    [SerializeField] private Toggle toggle;
    [Tooltip("Punches the toggle when it's changed. Optional.")]
    [SerializeField] private UIPunch punch;

    protected override void Awake()
    {
        base.Awake();
        if (toggle != null) toggle.onValueChanged.AddListener(HandleChanged);
        else Debug.LogError($"{name}: SettingToggleRowUI has no Toggle.", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (toggle != null) toggle.onValueChanged.RemoveListener(HandleChanged);
    }

    public override GameObject SelectableObject => toggle != null ? toggle.gameObject : gameObject;

    public override void ShowValue()
    {
        if (toggle != null && CanChange) toggle.SetIsOnWithoutNotify(Store.GetBool(Definition));
    }

    private void HandleChanged(bool isOn)
    {
        if (!CanChange) return;
        Store.SetBool(Definition, isOn);
        if (punch != null) punch.Play();
    }
}
