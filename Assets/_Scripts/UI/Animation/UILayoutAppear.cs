using UnityEngine;

/// <summary>
/// Like UIAppear, but for objects a layout group positions, such as HUD tracker rows: fades in and
/// slides in from an offset whenever enabled, and Hide() plays an exit before disabling. It follows
/// the layout's position instead of remembering its own, so rows can move while they animate.
/// </summary>
/// <remarks>
/// Siblings can cascade: each one waits Sibling Stagger seconds per active sibling above it.
/// Uses unscaled time. Needs a CanvasGroup on this object to fade.
/// </remarks>
[DisallowMultipleComponent]
public class UILayoutAppear : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [SerializeField] private float delay;
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private float hideDuration = 0.18f;
    [Tooltip("Extra delay per active sibling above this one, so a list cascades in.")]
    [SerializeField] private float siblingStagger;

    [Header("Start from")]
    [Tooltip("Offset in UI pixels it slides in from, and back out to on Hide.")]
    [SerializeField] private Vector2 fromOffset = new Vector2(16f, 0f);
    [SerializeField, Range(0f, 1f)] private float fromAlpha;

    [Header("Feel")]
    [SerializeField] private AnimationCurve motionCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3.2f), new Keyframe(0.6f, 1.06f), new Keyframe(1f, 1f));
    [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private RectTransform rect;
    private CanvasGroup canvasGroup;
    private Vector2 restPosition;
    private Vector2 lastApplied;
    private bool hasApplied;
    private bool isPlaying;
    private bool isHiding;
    private bool isHidePending;
    private float elapsed;
    private float motion = 1f;
    private float fade = 1f;
    private float hideStartMotion;
    private float hideStartFade;

    /// <summary>
    /// True while the exit plays, and also while it's paused because a parent was turned off midway:
    /// callers that want the object back call Play, which cancels both.
    /// </summary>
    public bool IsHiding => isHiding || isHidePending;

    private void Awake()
    {
        rect = (RectTransform)transform;
        TryGetComponent(out canvasGroup);
    }

    private void OnEnable()
    {
        if (isHidePending) FinishPendingHide();
        else Play(siblingStagger * CountActiveSiblingsAbove());
    }

    private void OnDisable()
    {
        // A parent turned off mid-exit (such as a folded tracker section) must not bring this back later.
        isHidePending = isHiding;
        isPlaying = false;
        isHiding = false;
        Apply(1f, 1f);
        hasApplied = false;
    }

    // Can't deactivate while a parent is being activated, so finish the exit on the next LateUpdate.
    private void FinishPendingHide()
    {
        isHidePending = false;
        Apply(0f, 0f);
        hideStartMotion = 0f;
        hideStartFade = 0f;
        elapsed = hideDuration;
        isHiding = true;
        isPlaying = true;
    }

    /// <summary>Plays the entrance from the start, cancelling an exit in progress.</summary>
    public void Play(float extraDelay = 0f)
    {
        isHidePending = false;
        elapsed = -(delay + extraDelay);
        isHiding = false;
        isPlaying = true;
        Apply(0f, 0f);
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

    // LateUpdate, so a layout that moved the row this frame is seen before the offset is added.
    private void LateUpdate()
    {
        if (!isPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        if (isHiding) UpdateHide();
        else UpdateShow();
    }

    private void UpdateShow()
    {
        if (elapsed < 0f)
        {
            Apply(0f, 0f);
            return;
        }
        float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
        Apply(motionCurve.Evaluate(t), fadeCurve.Evaluate(t));
        if (t < 1f) return;
        isPlaying = false;
        hasApplied = false;
    }

    private void UpdateHide()
    {
        float t = Mathf.Clamp01(elapsed / hideDuration);
        float eased = fadeCurve.Evaluate(t);
        Apply(Mathf.Lerp(hideStartMotion, 0f, eased), Mathf.Lerp(hideStartFade, 0f, eased));
        if (t < 1f) return;
        // The exit is finished, so OnDisable mustn't treat it as interrupted and hide again on the next show.
        isHiding = false;
        isPlaying = false;
        gameObject.SetActive(false);
    }

    private void Apply(float motionAmount, float fadeAmount)
    {
        motion = motionAmount;
        fade = fadeAmount;
        if (rect == null) return;

        // If the layout moved the row since the last frame, that's the new resting place.
        if (!hasApplied || rect.anchoredPosition != lastApplied) restPosition = rect.anchoredPosition;
        Vector2 offset = fromOffset * (1f - motionAmount);
        lastApplied = restPosition + new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
        rect.anchoredPosition = lastApplied;
        hasApplied = true;

        if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(fromAlpha, 1f, fadeAmount);
    }

    private int CountActiveSiblingsAbove()
    {
        Transform parent = transform.parent;
        if (parent == null) return 0;
        int count = 0;
        int index = transform.GetSiblingIndex();
        for (int i = 0; i < index; i++)
        {
            if (parent.GetChild(i).gameObject.activeSelf) count++;
        }
        return count;
    }
}
