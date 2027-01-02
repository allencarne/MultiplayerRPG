using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The HUD's experience bar: a segmented bar whose fill sweeps up to each gain, with a bright spark at
/// its edge, and flashes and pulses at every level-up, carrying the leftover into the next level.
/// Hovering it shows the level and the amount.
/// </summary>
/// <remarks>
/// It only reads what the server already sends (level, current and required experience), so it adds
/// no network traffic and can't change anyone's experience.
/// The three values arrive as separate changes; the bar gathers a frame's changes and reads them once
/// at the end of the frame, so a level-up never shows as a drop followed by a jump.
/// ExperienceBarAnimator and ExperienceProgressRules hold the rules; this draws them.
/// </remarks>
public class ExperienceBarView : MonoBehaviour, ITooltipSource
{
    [Tooltip("The player whose experience this shows.")]
    [SerializeField] private PlayerStats stats;

    [Header("Bar parts")]
    [Tooltip("The main fill. A horizontal Filled image.")]
    [SerializeField] private Image fill;
    [Tooltip("Shows the whole gain at once, ahead of the fill. A horizontal Filled image behind the fill.")]
    [SerializeField] private Image pendingBand;
    [Tooltip("Rides the fill's leading edge while it moves. Anchored to the bar's height.")]
    [SerializeField] private RectTransform spark;
    [SerializeField] private CanvasGroup sparkGroup;
    [Tooltip("Copied to make the breaks in the bar. Anchored to the bar's height, at the first break.")]
    [SerializeField] private RectTransform segmentTemplate;
    [SerializeField, Min(1)] private int segmentCount = 10;
    [Tooltip("Pulses on each gain; its flash target (a see-through overlay) flashes at each level-up.")]
    [SerializeField] private UIPunch punch;
    [Tooltip("Optional. Refreshed when the numbers change while the tooltip shows.")]
    [SerializeField] private TooltipTrigger tooltipTrigger;

    [Header("Feel")]
    [Tooltip("Slowest fill speed, in bars per second.")]
    [SerializeField, Min(0.01f)] private float minSpeed = 0.35f;
    [Tooltip("How much faster the fill moves per bar still to go, so big gains don't drag.")]
    [SerializeField, Min(0f)] private float catchUpRate = 2.2f;
    [Tooltip("Seconds the gain shows alone before the fill starts.")]
    [SerializeField, Min(0f)] private float startDelay = 0.15f;
    [Tooltip("The most level-ups animated for one gain; a bigger gain skips ahead.")]
    [SerializeField, Min(1)] private int maxAnimatedLevels = 3;
    [SerializeField, Min(0.01f)] private float sparkFadeIn = 0.1f;
    [SerializeField, Min(0.01f)] private float sparkFadeOut = 0.35f;
    [SerializeField, Min(0f)] private float gainPunchScale = 0.6f;
    [SerializeField, Min(0f)] private float levelUpPunchScale = 2.5f;
    [Tooltip("The level-up flash colour comes from the current theme's Bars palette.")]
    [SerializeField] private UIThemeSettings themeSettings;

    // Used only when themeSettings is not assigned, so the flash still plays.
    private readonly UIBarPalette fallbackColors = new UIBarPalette();
    private readonly ExperienceProgressRules rules = new ExperienceProgressRules();
    private ExperienceBarAnimator animator;
    private bool hasChanges;
    private bool hasShownProgress;
    private float sparkAlpha;

    private void Awake()
    {
        if (stats == null || fill == null || pendingBand == null)
            Debug.LogError($"{name}: ExperienceBarView is missing its stats, fill or pending band, so the bar won't move.", this);
        BuildSegments();
    }

    // A fresh animator each time, so the bar snaps to where the player is instead of replaying what it missed.
    private void OnEnable()
    {
        animator = new ExperienceBarAnimator(minSpeed, catchUpRate, startDelay, maxAnimatedLevels);
        hasShownProgress = false;
        hasChanges = true;
        sparkAlpha = 0f;
        if (stats == null) return;
        stats.CurrentExperience.OnValueChanged += HandleExperienceChanged;
        stats.RequiredExperience.OnValueChanged += HandleExperienceChanged;
        stats.PlayerLevel.OnValueChanged += HandleLevelChanged;
    }

    private void OnDisable()
    {
        if (stats == null) return;
        stats.CurrentExperience.OnValueChanged -= HandleExperienceChanged;
        stats.RequiredExperience.OnValueChanged -= HandleExperienceChanged;
        stats.PlayerLevel.OnValueChanged -= HandleLevelChanged;
    }

    private void HandleExperienceChanged(float oldValue, float newValue) => hasChanges = true;
    private void HandleLevelChanged(int oldValue, int newValue) => hasChanges = true;

    // After every change of the frame has arrived, so a level-up is read whole.
    private void LateUpdate()
    {
        if (hasChanges) ReadProgress();
        if (!hasShownProgress) return;
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        int levelUps = animator.Advance(deltaTime);
        if (levelUps > 0) PlayLevelUp();
        StepSpark(deltaTime);
        Draw();
    }

    private void ReadProgress()
    {
        // Before the first real values arrive, the stats are all zero: showing them would make the bar
        // race through every level once they do.
        if (stats == null || !stats.IsSpawned || stats.RequiredExperience.Value <= 0f) return;
        hasChanges = false;
        float progress = rules.ToProgress(stats.PlayerLevel.Value, stats.CurrentExperience.Value, stats.RequiredExperience.Value);
        bool isGain = hasShownProgress && progress > animator.Target + 0.0001f && !animator.IsAnimating;
        animator.SetTarget(progress);
        hasShownProgress = true;
        if (isGain && punch != null) punch.Play(gainPunchScale);
        if (tooltipTrigger != null) tooltipTrigger.Refresh();
    }

    private void PlayLevelUp()
    {
        if (punch == null) return;
        UIBarPalette colors = themeSettings != null && themeSettings.CurrentTheme != null
            ? themeSettings.CurrentTheme.Bars
            : fallbackColors;
        punch.Flash(colors.LevelUpFlash, levelUpPunchScale);
    }

    // Brightens while the fill moves and fades once it settles.
    private void StepSpark(float deltaTime)
    {
        float goal = animator.IsAnimating ? 1f : 0f;
        float rate = goal > sparkAlpha ? 1f / sparkFadeIn : 1f / sparkFadeOut;
        sparkAlpha = Mathf.MoveTowards(sparkAlpha, goal, rate * deltaTime);
    }

    private void Draw()
    {
        fill.fillAmount = animator.Fill;
        pendingBand.fillAmount = animator.PendingFill;
        if (spark != null)
        {
            spark.anchorMin = new Vector2(animator.Fill, spark.anchorMin.y);
            spark.anchorMax = new Vector2(animator.Fill, spark.anchorMax.y);
        }
        if (sparkGroup != null) sparkGroup.alpha = sparkAlpha;
    }

    // Copies the template into evenly spaced breaks, once.
    private void BuildSegments()
    {
        if (segmentTemplate == null) return;
        PlaceSegment(segmentTemplate, 1);
        for (int i = 2; i < segmentCount; i++)
        {
            RectTransform segment = Instantiate(segmentTemplate, segmentTemplate.parent);
            segment.name = segmentTemplate.name + " " + i;
            PlaceSegment(segment, i);
        }
        segmentTemplate.gameObject.SetActive(segmentCount > 1);
    }

    private void PlaceSegment(RectTransform segment, int index)
    {
        float x = (float)index / segmentCount;
        segment.anchorMin = new Vector2(x, segment.anchorMin.y);
        segment.anchorMax = new Vector2(x, segment.anchorMax.y);
        segment.anchoredPosition = new Vector2(0f, segment.anchoredPosition.y);
    }

    public bool FillTooltip(TooltipContent content)
    {
        if (stats == null || !stats.IsSpawned) return false;
        content.Title = "Level " + stats.PlayerLevel.Value;
        content.Body = rules.FormatAmount(stats.CurrentExperience.Value, stats.RequiredExperience.Value, CultureInfo.CurrentCulture);
        return true;
    }
}
