using UnityEngine;

/// <summary>A settings row that picks one of a few options with a stepper, such as "Quality  &lt; High &gt;".</summary>
public class SettingChoiceRowUI : SettingRowUI
{
    [SerializeField] private UIOptionStepper stepper;

    protected override void Awake()
    {
        base.Awake();
        if (stepper != null) stepper.ValueChanged += HandleChanged;
        else Debug.LogError($"{name}: SettingChoiceRowUI has no UIOptionStepper.", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (stepper != null) stepper.ValueChanged -= HandleChanged;
    }

    public override GameObject SelectableObject => stepper != null ? stepper.gameObject : gameObject;

    public override void ShowValue()
    {
        if (stepper != null && CanChange) stepper.SetOptions(Definition.Options, Store.GetChoice(Definition));
    }

    private void HandleChanged(int index)
    {
        if (CanChange) Store.SetChoice(Definition, index);
    }
}
