using System;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One nearby event on the HUD tracker: its name, objective, a progress bar and a timer bar. Follows
/// the totem's network values while bound, so it only redraws when the server changes one. Hidden
/// while the totem's event hasn't started. Slides in when the event starts, its bars glide rather
/// than jump, each kill or pickup punches the objective, and the last seconds tick on the timer.
/// </summary>
public class TrackerEventEntryUI : MonoBehaviour
{
    private const int CountdownSeconds = 10;
    // How fast the bars catch up with their values; higher is snappier.
    private const float BarSharpness = 10f;

    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text timerText;
    [Tooltip("Stretched from the left by the progress, through its right anchor.")]
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private RectTransform timerFill;

    [Header("Juice (optional)")]
    [SerializeField] private UIAppear appear;
    [SerializeField] private UIPunch namePunch;
    [SerializeField] private UIPunch objectivePunch;
    [SerializeField] private UIPunch timerPunch;

    private Totem totem;
    // Set by HudTrackerUI from the UI theme; these are only the values until it does.
    private Color flashColor = new Color(1f, 0.93f, 0.74f);
    private Color eventColor = new Color(1f, 0.76f, 0.28f);
    private Color completeColor = new Color(0.5f, 0.84f, 0.5f);
    private Color failColor = new Color(0.9f, 0.3f, 0.3f);
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private float progressTarget;
    private float progressShown;
    private float timerTarget;
    private float timerShown;

    /// <summary>Raised when the event starts, so the tracker can count it.</summary>
    public event Action RunningChanged;

    /// <summary>Raised when the event's progress goes up (a kill or pickup), so the tracker can show its background.</summary>
    public event Action ProgressMade;

    public Totem Totem => totem;
    public bool IsRunning => totem != null && totem.IsEventRunning;

    public void SetColors(Color eventColor, Color completeColor, Color failColor, Color quietColor, Color flashColor)
    {
        this.flashColor = flashColor;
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
            totem.NetEventProgress.OnValueChanged += OnProgressChanged;
            totem.NetEventGoal.OnValueChanged += OnGoalChanged;
        }
        Redraw();
    }

    public void Unbind()
    {
        Unsubscribe();
        Redraw();
    }

    // No redraw here: a destroyed entry can't be turned off or animated.
    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (totem != null)
        {
            totem.NetEventName.OnValueChanged -= OnTextChanged;
            totem.NetEventObjective.OnValueChanged -= OnTextChanged;
            totem.NetEventTime.OnValueChanged -= OnTimeChanged;
            totem.NetEventProgress.OnValueChanged -= OnProgressChanged;
            totem.NetEventGoal.OnValueChanged -= OnGoalChanged;
        }
        totem = null;
    }

    private void OnTextChanged(FixedString64Bytes previous, FixedString64Bytes current) => Redraw();

    private void OnTimeChanged(float previous, float current)
    {
        Redraw();
        int secondsLeft = Mathf.CeilToInt(current);
        bool isNewSecond = secondsLeft != Mathf.CeilToInt(previous);
        if (isNewSecond && secondsLeft > 0 && secondsLeft <= CountdownSeconds && !IsComplete() && timerPunch != null) timerPunch.Flash(failColor);
    }

    private void OnProgressChanged(int previous, int current)
    {
        Redraw();
        if (current <= previous || totem == null) return;
        ProgressMade?.Invoke();
        if (IsComplete())
        {
            if (namePunch != null) namePunch.Flash(completeColor);
        }
        else if (objectivePunch != null) objectivePunch.Flash(flashColor);
    }

    private void OnGoalChanged(int previous, int current)
    {
        Redraw();
        RunningChanged?.Invoke();
    }

    // The bars glide toward their values instead of jumping. Only runs while the event is on screen.
    private void Update()
    {
        float step = 1f - Mathf.Exp(-BarSharpness * Time.unscaledDeltaTime);
        progressShown = Approach(progressShown, progressTarget, step);
        timerShown = Approach(timerShown, timerTarget, step);
        SetFill(progressFill, progressShown);
        SetFill(timerFill, timerShown);
    }

    private float Approach(float shown, float target, float step)
    {
        float next = Mathf.Lerp(shown, target, step);
        return Mathf.Abs(next - target) < 0.002f ? target : next;
    }

    private void Redraw()
    {
        if (!IsRunning)
        {
            Leave();
            return;
        }
        Show();

        int goal = totem.NetEventGoal.Value;
        int progress = totem.NetEventProgress.Value;
        float time = totem.NetEventTime.Value;
        bool isComplete = progress >= goal;
        bool hasFailed = !isComplete && time <= 0f;

        SetText(nameText, totem.NetEventName.Value.ToString(), eventColor, namePunch);
        SetText(objectiveText, totem.NetEventObjective.Value.ToString(), quietColor, objectivePunch);
        progressTarget = Mathf.Clamp01((float)progress / goal);
        if (progressFillImage != null) progressFillImage.color = isComplete ? completeColor : eventColor;

        string timer = isComplete ? "Complete!" : hasFailed ? "Failed" : $"{Mathf.CeilToInt(time)}s left";
        SetText(timerText, timer, isComplete ? completeColor : hasFailed ? failColor : quietColor, timerPunch);
        timerTarget = totem.EventDuration > 0f ? Mathf.Clamp01(time / totem.EventDuration) : 0f;
    }

    // Starts the bars empty, so they fill up as the entry slides in.
    private void Show()
    {
        if (gameObject.activeSelf)
        {
            if (appear != null && appear.IsHiding) appear.Play();
            return;
        }
        progressShown = 0f;
        timerShown = 0f;
        gameObject.SetActive(true);
    }

    // Keeps its last text while it slides away.
    private void Leave()
    {
        if (!gameObject.activeSelf) return;
        if (appear == null || !appear.isActiveAndEnabled) gameObject.SetActive(false);
        else if (!appear.IsHiding) appear.Hide();
    }

    private bool IsComplete() => totem != null && totem.NetEventProgress.Value >= totem.NetEventGoal.Value;

    private void SetText(TMP_Text text, string value, Color color, UIPunch punch)
    {
        if (text == null) return;
        text.text = value;
        if (punch != null) punch.SetRestColor(color);
        else text.color = color;
    }

    private void SetFill(RectTransform fill, float ratio)
    {
        if (fill == null || Mathf.Approximately(fill.anchorMax.x, ratio)) return;
        Vector2 anchorMax = fill.anchorMax;
        anchorMax.x = ratio;
        fill.anchorMax = anchorMax;
    }
}
