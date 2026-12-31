using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A settings row with a slider and its value, such as "Music  ----o--  80%".</summary>
public class SettingSliderRowUI : SettingRowUI
{
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text valueText;

    private bool isShowing;

    protected override void Awake()
    {
        base.Awake();
        if (slider != null) slider.onValueChanged.AddListener(HandleChanged);
        else Debug.LogError($"{name}: SettingSliderRowUI has no Slider.", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (slider != null) slider.onValueChanged.RemoveListener(HandleChanged);
    }

    public override GameObject SelectableObject => slider != null ? slider.gameObject : gameObject;

    public override void ShowValue()
    {
        if (slider == null || !CanChange) return;
        // Changing a slider's range can clamp its value and raise onValueChanged, which would save the
        // previous setting's value into this one. Ignore changes until the new value is shown.
        isShowing = true;
        slider.wholeNumbers = false;
        slider.minValue = Definition.MinValue;
        slider.maxValue = Definition.MaxValue;
        float value = Store.GetFloat(Definition);
        slider.SetValueWithoutNotify(value);
        isShowing = false;
        ShowNumber(value);
    }

    private void HandleChanged(float value)
    {
        if (isShowing || !CanChange) return;
        float snapped = Rules.SnapSlider(value, Definition.MinValue, Definition.MaxValue, Definition.Step);
        if (!Mathf.Approximately(snapped, value)) slider.SetValueWithoutNotify(snapped);
        Store.SetFloat(Definition, snapped);
        ShowNumber(snapped);
    }

    private void ShowNumber(float value)
    {
        if (valueText != null) valueText.text = Rules.FormatValue(value, Definition.ValueFormat);
    }
}
