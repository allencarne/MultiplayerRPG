using System;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One nearby event on the HUD tracker: its name, objective, a progress bar and a timer bar. Follows
/// the totem's network values while bound, so it only redraws when the server changes one. Hidden
/// while the totem's event hasn't started.
/// </summary>
public class TrackerEventEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text timerText;
    [Tooltip("Stretched from the left by the progress, through its right anchor.")]
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private RectTransform timerFill;

    private Totem totem;
    private Color eventColor = new Color(0.91f, 0.57f, 0.23f);
    private Color completeColor = new Color(0.5f, 0.84f, 0.5f);
    private Color failColor = new Color(0.9f, 0.3f, 0.3f);
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);

    /// <summary>Raised when the event starts, so the tracker can count it.</summary>
    public event Action RunningChanged;

    public Totem Totem => totem;
    public bool IsRunning => totem != null && totem.IsEventRunning;

    public void SetColors(Color eventColor, Color completeColor, Color failColor, Color quietColor)
    {
        this.eventColor = eventColor;
        this.completeColor = completeColor;
        this.failColor = failColor;
        this.quietColor = quietColor;
        Redraw();
    }

    public void Bind(Totem newTotem)
    {
        if (totem == newTotem) return;
        Unbind();
        totem = newTotem;
        if (totem != null)
        {
            totem.NetEventName.OnValueChanged += OnTextChanged;
            totem.NetEventObjective.OnValueChanged += OnTextChanged;
            totem.NetEventTime.OnValueChanged += OnTimeChanged;
            totem.NetEventProgress.OnValueChanged += OnNumberChanged;
            totem.NetEventGoal.OnValueChanged += OnGoalChanged;
        }
        Redraw();
    }

    public void Unbind()
    {
        if (totem != null)
        {
            totem.NetEventName.OnValueChanged -= OnTextChanged;
            totem.NetEventObjective.OnValueChanged -= OnTextChanged;
            totem.NetEventTime.OnValueChanged -= OnTimeChanged;
            totem.NetEventProgress.OnValueChanged -= OnNumberChanged;
            totem.NetEventGoal.OnValueChanged -= OnGoalChanged;
        }
        totem = null;
        Redraw();
    }

    private void OnDestroy() => Unbind();

    private void OnTextChanged(FixedString64Bytes previous, FixedString64Bytes current) => Redraw();
    private void OnTimeChanged(float previous, float current) => Redraw();
    private void OnNumberChanged(int previous, int current) => Redraw();

    private void OnGoalChanged(int previous, int current)
    {
        Redraw();
        RunningChanged?.Invoke();
    }

    private void Redraw()
    {
        bool isShown = IsRunning;
        if (gameObject.activeSelf != isShown) gameObject.SetActive(isShown);
        if (!isShown) return;

        int goal = totem.NetEventGoal.Value;
        int progress = totem.NetEventProgress.Value;
        float time = totem.NetEventTime.Value;
        bool isComplete = progress >= goal;
        bool hasFailed = !isComplete && time <= 0f;

        SetText(nameText, totem.NetEventName.Value.ToString(), eventColor);
        SetText(objectiveText, totem.NetEventObjective.Value.ToString(), quietColor);
        SetFill(progressFill, (float)progress / goal);
        if (progressFillImage != null) progressFillImage.color = isComplete ? completeColor : eventColor;

        string timer = isComplete ? "Complete!" : hasFailed ? "Failed" : $"{Mathf.CeilToInt(time)}s left";
        SetText(timerText, timer, isComplete ? completeColor : hasFailed ? failColor : quietColor);
        SetFill(timerFill, totem.EventDuration > 0f ? time / totem.EventDuration : 0f);
    }

    private void SetText(TMP_Text text, string value, Color color)
    {
        if (text == null) return;
        text.text = value;
        text.color = color;
    }

    private void SetFill(RectTransform fill, float ratio)
    {
        if (fill == null) return;
        Vector2 anchorMax = fill.anchorMax;
        anchorMax.x = Mathf.Clamp01(ratio);
        fill.anchorMax = anchorMax;
    }
}
