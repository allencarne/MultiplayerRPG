using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays an entrance whenever this object is enabled: fades in (with a CanvasGroup), slides in from
/// a side and/or grows, then settles exactly at its resting place. Call Hide() instead of
/// SetActive(false) to play a short exit before the object is turned off.
/// </summary>
/// <remarks>
/// Pick a Role to take the timing from the shared UIMotionProfile (tune once, every panel follows);
/// Custom uses the values on this component. Inside a layout group it follows the layout's position,
/// so list rows can slide while the list moves them. Siblings can cascade in with Sibling Stagger.
/// Don't combine a slide with a UISelectionFeedback in Size mode: both move the position.
/// Uses unscaled time, so menus still animate while the game is paused. A slow frame moves it on by at
/// most UIMotionProfile.MaxFrameStep, so a menu shown as a scene loads still plays its entrance.
/// </remarks>
[DisallowMultipleComponent]
public class UIAppear : MonoBehaviour
{
    [Header("Motion")]
    [SerializeField] private UIMotionProfile profile;
    [Tooltip("Takes this role's timing from the profile. Custom uses the values below.")]
    [SerializeField] private UIEntranceRole role = UIEntranceRole.Custom;
    [Tooltip("With a role: the side it slides in from. The profile sets how far.")]
    [SerializeField] private UISlideFrom slideFrom = UISlideFrom.None;

    [Header("Timing (seconds)")]
    [Tooltip("Always this component's own, even with a role.")]
    [SerializeField] private float delay;
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private float hideDuration = 0.15f;
    [Tooltip("Extra delay per active sibling above this one, so a list cascades in.")]
    [SerializeField] private float siblingStagger;

    [Header("Start from (Custom)")]
    [Tooltip("Needs a CanvasGroup on this object.")]
    [SerializeField, Range(0f, 1f)] private float fromAlpha;
    [Tooltip("Offset in UI pixels it slides in from. Zero = no slide.")]
    [SerializeField] private Vector2 fromOffset;
    [Tooltip("1 = no scaling.")]
    [SerializeField] private float fromScale = 1f;

    [Header("Feel (Custom)")]
    [Tooltip("Shape of the slide and scale. Going above 1 overshoots, then settles.")]
    [SerializeField] private AnimationCurve motionCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3.2f), new Keyframe(0.6f, 1.06f), new Keyframe(1f, 1f));
    [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Rounds the slide to whole pixels so pixel art never sits between pixels.")]
    [SerializeField] private bool snapToPixels = true;

    private RectTransform rect;
    private CanvasGroup canvasGroup;
    private Vector2 restPosition;
    private Vector2 lastApplied;
    private bool hasRest;
    private bool hasApplied;
    private bool followsLayout;
    private bool isPlaying;
    private bool isHiding;
    private bool isHidePending;
    private bool hasWarnedNoProfile;
    private float elapsed;
    private float motion = 1f;
    private float fade = 1f;
    private float hideStartMotion;
    private float hideStartFade;

    // The values in use: the role's from the profile, or this component's own for Custom.
    private float activeDuration;
    private float activeHideDuration;
    private float activeStagger;
    private float activeFromAlpha;
    private float activeFromScale = 1f;
    private Vector2 activeOffset;
    private AnimationCurve activeMotionCurve;
    private AnimationCurve activeFadeCurve;

    /// <summary>
    /// True while the exit plays, and also while it's paused because a parent was turned off midway:
    /// callers that want the object back call Play, which cancels both.
    /// </summary>
    public bool IsHiding => isHiding || isHidePending;

    private void Awake()
    {
        rect = (RectTransform)transform;
        TryGetComponent(out canvasGroup);
        ResolveMotion();
    }

    private void OnEnable()
    {
        followsLayout = IsPlacedByLayout();
        hasApplied = false;
        if (!hasRest && !followsLayout)
        {
            restPosition = rect.anchoredPosition;
            hasRest = true;
        }
        if (isHidePending) FinishPendingHide();
        else Play(GetSiblingDelay());
    }

    // Leave the object at rest, so code and the Editor always see its real position and scale.
    private void OnDisable()
    {
        // A parent turned off mid-exit (such as a folded tracker section) must not bring this back later.
        isHidePending = isHiding;
        isPlaying = false;
        isHiding = false;
        Apply(1f, 1f);
        hasApplied = false;
    }

    /// <summary>Plays the entrance from the start, cancelling an exit in progress.</summary>
    public void Play(float extraDelay = 0f)
    {
        ResolveMotion();
        isHidePending = false;
        elapsed = -(delay + extraDelay);
        isHiding = false;
        isPlaying = true;
        Apply(0f, 0f); // Set the start state now, so the object never flashes at full size for a frame.
    }

    /// <summary>Plays the exit from wherever the animation is now, then turns the object off.</summary>
    public void Hide()
    {
        if (!isActiveAndEnabled) return;
        if (activeHideDuration <= 0f)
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

    // LateUpdate, so a layout that moved the object this frame is seen before the offset is added.
    private void LateUpdate()
    {
        if (!isPlaying) return;
        elapsed += Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        if (isHiding) UpdateHide();
        else UpdateShow();
    }

    private void UpdateShow()
    {
        if (elapsed < 0f)
        {
            Apply(0f, 0f); // Re-applied while waiting, in case a layout moved the object back.
            return;
        }
        float t = activeDuration > 0f ? Mathf.Clamp01(elapsed / activeDuration) : 1f;
        Apply(activeMotionCurve.Evaluate(t), activeFadeCurve.Evaluate(t));
        if (t < 1f) return;
        isPlaying = false;
        hasApplied = false;
    }

    // Exits don't overshoot: they ease straight out from the current state.
    private void UpdateHide()
    {
        float t = Mathf.Clamp01(elapsed / activeHideDuration);
        float eased = activeFadeCurve.Evaluate(t);
        Apply(Mathf.Lerp(hideStartMotion, 0f, eased), Mathf.Lerp(hideStartFade, 0f, eased));
        if (t < 1f) return;
        // The exit is finished, so OnDisable mustn't treat it as interrupted and hide again on the next show.
        isHiding = false;
        isPlaying = false;
        gameObject.SetActive(false);
    }

    // Can't turn off while a parent is being turned on, so finish the exit on the next LateUpdate.
    private void FinishPendingHide()
    {
        isHidePending = false;
        Apply(0f, 0f);
        hideStartMotion = 0f;
        hideStartFade = 0f;
        elapsed = activeHideDuration;
        isHiding = true;
        isPlaying = true;
    }

    private void Apply(float motionAmount, float fadeAmount)
    {
        motion = motionAmount;
        fade = fadeAmount;
        if (rect == null) return;
        if (activeOffset != Vector2.zero) ApplyOffset(activeOffset * (1f - motionAmount));
        if (!Mathf.Approximately(activeFromScale, 1f))
        {
            float scale = Mathf.LerpUnclamped(activeFromScale, 1f, motionAmount);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
        if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(activeFromAlpha, 1f, fadeAmount);
    }

    private void ApplyOffset(Vector2 offset)
    {
        if (snapToPixels) offset = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
        if (followsLayout)
        {
            // If the layout moved it since the last frame, that's the new resting place.
            if (!hasApplied || rect.anchoredPosition != lastApplied) restPosition = rect.anchoredPosition;
            lastApplied = restPosition + offset;
            rect.anchoredPosition = lastApplied;
            hasApplied = true;
            return;
        }
        if (hasRest) rect.anchoredPosition = restPosition + offset;
    }

    private void ResolveMotion()
    {
        if (role != UIEntranceRole.Custom && profile != null)
        {
            UIMotionProfile.Entrance entrance = profile.GetEntrance(role);
            activeDuration = entrance.Duration;
            activeHideDuration = entrance.HideDuration;
            activeStagger = entrance.SiblingStagger;
            activeFromAlpha = entrance.Fades ? 0f : 1f;
            activeFromScale = entrance.FromScale;
            activeOffset = profile.GetSlideOffset(slideFrom, entrance.SlideDistance);
            activeMotionCurve = entrance.Overshoots ? profile.OvershootCurve : profile.EaseCurve;
            activeFadeCurve = profile.EaseCurve;
            return;
        }
        if (role != UIEntranceRole.Custom && !hasWarnedNoProfile)
        {
            hasWarnedNoProfile = true;
            Debug.LogWarning($"{name}: UIAppear uses the {role} role but has no UIMotionProfile; using its own values.", this);
        }
        activeDuration = duration;
        activeHideDuration = hideDuration;
        activeStagger = siblingStagger;
        activeFromAlpha = fromAlpha;
        activeFromScale = fromScale;
        activeOffset = fromOffset;
        activeMotionCurve = motionCurve;
        activeFadeCurve = fadeCurve;
    }

    private bool IsPlacedByLayout()
    {
        Transform parent = transform.parent;
        if (parent == null || !parent.TryGetComponent(out LayoutGroup _)) return false;
        return !TryGetComponent(out LayoutElement element) || !element.ignoreLayout;
    }

    private float GetSiblingDelay()
    {
        ResolveMotion();
        if (activeStagger <= 0f || transform.parent == null) return 0f;
        Transform parent = transform.parent;
        int above = 0;
        int index = transform.GetSiblingIndex();
        for (int i = 0; i < index; i++)
        {
            if (parent.GetChild(i).gameObject.activeSelf) above++;
        }
        return activeStagger * above;
    }
}
