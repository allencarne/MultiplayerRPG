using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pops this object's children in one after another whenever it is enabled. Works with children
/// that are created at runtime (for example the customization options), because it waits until
/// they exist before starting.
/// </summary>
/// <remarks>
/// Only scale is animated, so it is safe inside layout groups. A child with an IStaggerReveal
/// component (such as UIRevealParts) animates itself instead, for children too wide to pop whole.
/// Pick a Role to take the timing from the shared UIMotionProfile; Custom uses the values below.
/// </remarks>
public class UIStaggerChildren : MonoBehaviour
{
    // Children made in another script's Start may appear a frame after this object is enabled.
    private const int MaxFramesToWaitForChildren = 3;

    [Header("Motion")]
    [SerializeField] private UIMotionProfile profile;
    [Tooltip("Takes this role's timing from the profile. Custom uses the values below.")]
    [SerializeField] private UICascadeRole role = UICascadeRole.Custom;

    [Header("Custom")]
    [SerializeField] private float startDelay = 0.1f;
    [Tooltip("Seconds between one child starting and the next.")]
    [SerializeField] private float interval = 0.02f;
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private float fromScale;
    [SerializeField] private AnimationCurve curve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3.2f), new Keyframe(0.6f, 1.12f), new Keyframe(1f, 1f));

    private readonly List<Transform> children = new List<Transform>();
    private readonly List<IStaggerReveal> reveals = new List<IStaggerReveal>();
    private int framesWaited;
    private bool isWaiting;
    private bool isPlaying;
    private bool hasWarnedNoProfile;
    private float elapsed;

    // The values in use: the role's from the profile, or this component's own for Custom.
    private float activeStartDelay;
    private float activeInterval;
    private float activeDuration;
    private float activeFromScale;
    private AnimationCurve activeCurve;

    private void OnEnable() => Play();

    /// <summary>Pops the children in again, for when they change while the object stays enabled (such as a new tab).</summary>
    public void Play()
    {
        ResolveMotion();
        isWaiting = true;
        isPlaying = false;
        framesWaited = 0;
    }

    private void ResolveMotion()
    {
        if (role != UICascadeRole.Custom && profile != null)
        {
            UIMotionProfile.Cascade cascade = profile.GetCascade(role);
            activeStartDelay = cascade.StartDelay;
            activeInterval = cascade.Interval;
            activeDuration = cascade.Duration;
            activeFromScale = cascade.FromScale;
            activeCurve = profile.CascadeCurve;
            return;
        }
        if (role != UICascadeRole.Custom && !hasWarnedNoProfile)
        {
            hasWarnedNoProfile = true;
            Debug.LogWarning($"{name}: UIStaggerChildren uses the {role} role but has no UIMotionProfile; using its own values.", this);
        }
        activeStartDelay = startDelay;
        activeInterval = interval;
        activeDuration = duration;
        activeFromScale = fromScale;
        activeCurve = curve;
    }

    private void OnDisable()
    {
        isWaiting = false;
        isPlaying = false;
        SetAll(1f);
    }

    private void LateUpdate()
    {
        if (isWaiting) TryStart();
        if (!isPlaying) return;

        elapsed += Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        bool isDone = true;
        for (int i = 0; i < children.Count; i++)
        {
            float t = activeDuration > 0f ? Mathf.Clamp01((elapsed - activeStartDelay - activeInterval * i) / activeDuration) : 1f;
            if (t < 1f) isDone = false;
            SetProgress(i, t);
        }
        isPlaying = !isDone;
    }

    private void TryStart()
    {
        CollectChildren();
        framesWaited++;
        if (children.Count == 0 && framesWaited < MaxFramesToWaitForChildren) return;

        isWaiting = false;
        isPlaying = children.Count > 0;
        elapsed = 0f;
        SetAll(0f);
    }

    private void CollectChildren()
    {
        children.Clear();
        reveals.Clear();
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf) continue;
            children.Add(child);
            reveals.Add(child.TryGetComponent(out IStaggerReveal reveal) ? reveal : null);
        }
    }

    private void SetAll(float t)
    {
        for (int i = 0; i < children.Count; i++) SetProgress(i, t);
    }

    private void SetProgress(int index, float t)
    {
        float motion = Mathf.LerpUnclamped(activeFromScale, 1f, activeCurve.Evaluate(t));
        if (reveals[index] != null)
        {
            reveals[index].SetReveal(t, motion);
            return;
        }
        if (children[index] != null) children[index].localScale = new Vector3(motion, motion, 1f);
    }
}
