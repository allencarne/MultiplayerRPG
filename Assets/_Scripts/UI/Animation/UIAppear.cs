using UnityEngine;

/// <summary>
/// Plays an entrance whenever this object is enabled: fades in (with a CanvasGroup), slides in
/// from an offset and/or scales up, then settles exactly at its resting position and scale.
/// Call Hide() instead of SetActive(false) to play a short exit before the object is disabled.
/// </summary>
/// <remarks>
/// Slides move anchoredPosition, so don't slide an object whose position a layout group controls,
/// or one with a UISelectionFeedback in Size mode (it moves the position too). Fade and scale are fine.
/// Uses unscaled time, so menus still animate while the game is paused.
/// </remarks>
[DisallowMultipleComponent]
public class UIAppear : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [SerializeField] private float delay;
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private float hideDuration = 0.15f;

    [Header("Start from")]
    [Tooltip("Needs a CanvasGroup on this object.")]
    [SerializeField, Range(0f, 1f)] private float fromAlpha;
    [Tooltip("Offset in UI pixels it slides in from. Zero = no slide.")]
    [SerializeField] private Vector2 fromOffset;
    [Tooltip("1 = no scaling.")]
    [SerializeField] private float fromScale = 1f;

    [Header("Feel")]
    [Tooltip("Shape of the slide and scale. Going above 1 overshoots, then settles.")]
    [SerializeField] private AnimationCurve motionCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3.2f), new Keyframe(0.6f, 1.06f), new Keyframe(1f, 1f));
    [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Rounds the slide to whole pixels so pixel art never sits between pixels.")]
    [SerializeField] private bool snapToPixels = true;

    private RectTransform rect;
    private CanvasGroup canvasGroup;
    private Vector2 restPosition;
    private bool hasRest;
    private bool isPlaying;
    private bool isHiding;
    private float elapsed;
    private float motion = 1f;
    private float fade = 1f;
    private float hideStartMotion;
    private float hideStartFade;

    private void Awake()
    {
        rect = (RectTransform)transform;
        TryGetComponent(out canvasGroup);
    }

    private void OnEnable()
    {
        if (!hasRest)
        {
            restPosition = rect.anchoredPosition;
            hasRest = true;
        }
        Play();
    }

    // Leave the object at rest, so code and the Editor always see its real position and scale.
    private void OnDisable()
    {
        isPlaying = false;
        isHiding = false;
        Apply(1f, 1f);
    }

    public void Play()
    {
        elapsed = -delay;
        isHiding = false;
        isPlaying = true;
        Apply(0f, 0f); // Set the start state now, so the object never flashes at full size for a frame.
    }

    /// <summary>Plays the exit from wherever the animation is now, then disables the object.</summary>
    public void Hide()
    {
        if (!isActiveAndEnabled) return;
        if (hideDuration <= 0f)
        {
            gameObject.SetActive(false);
            return;
        }
        hideStartMotion = motion;
        hideStartFade = fade;
        elapsed = 0f;
        isHiding = true;
        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        if (isHiding) UpdateHide();
        else UpdateShow();
    }

    private void UpdateShow()
    {
        if (elapsed < 0f) return;
        float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
        Apply(motionCurve.Evaluate(t), fadeCurve.Evaluate(t));
        if (t >= 1f) isPlaying = false;
    }

    // Exits don't overshoot: they ease straight out from the current state.
    private void UpdateHide()
    {
        float t = Mathf.Clamp01(elapsed / hideDuration);
        float eased = fadeCurve.Evaluate(t);
        Apply(Mathf.Lerp(hideStartMotion, 0f, eased), Mathf.Lerp(hideStartFade, 0f, eased));
        if (t >= 1f) gameObject.SetActive(false);
    }

    private void Apply(float motionAmount, float fadeAmount)
    {
        motion = motionAmount;
        fade = fadeAmount;

        if (fromOffset != Vector2.zero && hasRest)
        {
            Vector2 offset = fromOffset * (1f - motionAmount);
            if (snapToPixels) offset = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
            rect.anchoredPosition = restPosition + offset;
        }

        if (!Mathf.Approximately(fromScale, 1f))
        {
            float scale = Mathf.LerpUnclamped(fromScale, 1f, motionAmount);
            rect.localScale = new Vector3(scale, scale, 1f);
        }

        if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(fromAlpha, 1f, fadeAmount);
    }
}
