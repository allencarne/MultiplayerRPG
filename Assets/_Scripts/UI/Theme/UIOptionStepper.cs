using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// "&lt; High &gt;": picks one of a few options with arrow buttons, or left / right on a controller while
/// it's selected. A kit piece (Prefab_UI_Kit_Stepper). Its arrows aren't navigable themselves; the
/// stepper is the one thing a controller selects.
/// </summary>
public class UIOptionStepper : Selectable
{
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private TMP_Text valueText;
    [Tooltip("Punches the value when it changes. Optional.")]
    [SerializeField] private UIPunch valuePunch;
    [Tooltip("Going past the last option comes back to the first.")]
    [SerializeField] private bool wraps = true;

    private readonly List<string> options = new List<string>();

    public event Action<int> ValueChanged;

    public int Index { get; private set; }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!Application.isPlaying) return;
        if (leftButton != null) leftButton.onClick.AddListener(StepLeft);
        if (rightButton != null) rightButton.onClick.AddListener(StepRight);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (leftButton != null) leftButton.onClick.RemoveListener(StepLeft);
        if (rightButton != null) rightButton.onClick.RemoveListener(StepRight);
    }

    /// <summary>Sets the options and which one shows, without raising ValueChanged.</summary>
    public void SetOptions(IReadOnlyList<string> values, int selected)
    {
        options.Clear();
        if (values != null) options.AddRange(values);
        Index = options.Count == 0 ? 0 : Mathf.Clamp(selected, 0, options.Count - 1);
        ShowValue();
    }

    /// <summary>Moves one option left (-1) or right (+1).</summary>
    public void Step(int direction)
    {
        if (options.Count < 2 || direction == 0) return;
        int next = Index + Math.Sign(direction);
        if (wraps) next = (next + options.Count) % options.Count;
        else next = Mathf.Clamp(next, 0, options.Count - 1);
        if (next == Index) return;
        Index = next;
        ShowValue();
        if (valuePunch != null) valuePunch.Play();
        ValueChanged?.Invoke(Index);
    }

    public override void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left) Step(-1);
        else if (eventData.moveDir == MoveDirection.Right) Step(1);
        else base.OnMove(eventData);
    }

    private void StepLeft() => Step(-1);
    private void StepRight() => Step(1);

    private void ShowValue()
    {
        if (valueText != null) valueText.text = options.Count > 0 ? options[Index] : string.Empty;
    }
}
