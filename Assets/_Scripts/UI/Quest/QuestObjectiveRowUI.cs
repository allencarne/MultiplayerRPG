using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One objective in the Quest Info panel: a tick box, the objective's text, a count such as 3/8 and
/// a thin progress bar. Objectives that need only one of something hide the count and bar.
/// </summary>
public class QuestObjectiveRowUI : ThemedElement
{
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text count;
    [Tooltip("The empty box. Turns the done colour once the objective is complete.")]
    [SerializeField] private Image box;
    [Tooltip("The fill inside the box, shown once the objective is complete.")]
    [SerializeField] private Image tick;
    [SerializeField] private GameObject bar;
    [Tooltip("Stretched from the left by the progress, through its right anchor.")]
    [SerializeField] private RectTransform barFill;
    [SerializeField] private Image barFillImage;

    private Color textColor = Color.white;
    private Color quietColor = new Color(0.86f, 0.8f, 0.7f);
    private Color accentColor = new Color(1f, 0.93f, 0.74f);
    private Color doneTextColor = new Color(0.5f, 0.5f, 0.5f);
    private Color doneColor = new Color(0.5f, 0.84f, 0.5f);
    private bool isDone;

    private bool IsReady => description != null && count != null && box != null && tick != null;

    private void Awake()
    {
        if (!IsReady) Debug.LogError($"{name}: QuestObjectiveRowUI is missing its description, count, box or tick.", this);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        textColor = theme.GetTextColor(UITextColorRole.Primary);
        quietColor = theme.GetTextColor(UITextColorRole.Secondary);
        accentColor = theme.GetTextColor(UITextColorRole.Accent);
        doneTextColor = theme.GetTextColor(UITextColorRole.Disabled);
        ApplyColors();
    }

    /// <param name="formattedText">The objective text with the quest keyword colours already applied.</param>
    /// <param name="plainText">The text without colours, struck through once the objective is done.</param>
    /// <param name="completeColor">The panel's colour for finished things.</param>
    public void SetContent(string formattedText, string plainText, int current, int required, Color completeColor)
    {
        if (!IsReady) return;
        isDone = current >= required;
        doneColor = completeColor;

        description.text = isDone ? $"<s>{plainText}</s>" : formattedText;
        bool showsProgress = required > 1;
        if (count.gameObject.activeSelf != showsProgress) count.gameObject.SetActive(showsProgress);
        if (bar != null && bar.activeSelf != showsProgress) bar.SetActive(showsProgress);
        if (showsProgress)
        {
            count.text = $"{Mathf.Min(current, required)}/{required}";
            SetProgress(required > 0 ? (float)current / required : 0f);
        }
        ApplyColors();
    }

    private void SetProgress(float ratio)
    {
        if (barFill == null) return;
        Vector2 anchorMax = barFill.anchorMax;
        anchorMax.x = Mathf.Clamp01(ratio);
        barFill.anchorMax = anchorMax;
    }

    private void ApplyColors()
    {
        if (!IsReady) return;
        description.color = isDone ? doneTextColor : textColor;
        count.color = isDone ? doneColor : quietColor;
        box.color = isDone ? doneColor : quietColor;
        tick.enabled = isDone;
        tick.color = doneColor;
        if (barFillImage != null) barFillImage.color = isDone ? doneColor : accentColor;
    }
}
