using System;
using UnityEngine;

/// <summary>
/// The timing for every UI animation role, in one asset, the way UITheme holds every text style.
/// Animation components pick a role (Window, Row, Nudge...) and read its values from here, so changing
/// one number here changes that animation on every panel. A component set to Custom ignores this.
/// </summary>
/// <remarks>Shared by all panels; it's an asset so network-spawned prefabs like the player HUD can reference it.</remarks>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/UI Motion Profile")]
public class UIMotionProfile : ScriptableObject
{
    /// <summary>
    /// The most time one frame may move a UI animation forward. A slow frame (such as the one after
    /// a scene loads) then pauses the animation instead of skipping it to the end. Used by every
    /// animation component, including those set to Custom.
    /// </summary>
    public const float MaxFrameStep = 1f / 30f;

    [Serializable]
    public struct Entrance
    {
        public float Duration;
        [Tooltip("Seconds to play the exit when hidden. 0 hides at once.")]
        public float HideDuration;
        [Tooltip("UI pixels it slides in from, toward the side each object picks.")]
        public float SlideDistance;
        [Tooltip("1 = no grow.")]
        public float FromScale;
        [Tooltip("Fades from transparent (needs a CanvasGroup on the object).")]
        public bool Fades;
        [Tooltip("Uses the overshoot curve, so it pops a little past its place before settling.")]
        public bool Overshoots;
        [Tooltip("Extra delay per active sibling above it, so a list cascades in.")]
        public float SiblingStagger;
    }

    [Serializable]
    public struct Cascade
    {
        public float StartDelay;
        [Tooltip("Seconds between one child starting and the next.")]
        public float Interval;
        public float Duration;
        public float FromScale;
    }

    [Serializable]
    public struct Punch
    {
        [Tooltip("Roughly how far it swells, in percent of its size.")]
        public float Strength;
        public float Frequency;
        [Range(0.05f, 1f)] public float Damping;
        public float FlashDuration;
    }

    [Header("Entrances (UIAppear)")]
    [SerializeField] private Entrance window = new Entrance { Duration = 0.3f, HideDuration = 0.15f, SlideDistance = 6f, FromScale = 0.94f, Fades = true, Overshoots = true };
    [SerializeField] private Entrance page = new Entrance { Duration = 0.25f, SlideDistance = 6f, FromScale = 1f, Fades = true, Overshoots = true };
    [SerializeField] private Entrance row = new Entrance { Duration = 0.3f, HideDuration = 0.18f, SlideDistance = 12f, FromScale = 1f, Fades = true, Overshoots = true, SiblingStagger = 0.04f };
    [SerializeField] private Entrance pop = new Entrance { Duration = 0.25f, FromScale = 0f, Overshoots = true };
    [SerializeField] private Entrance fade = new Entrance { Duration = 0.3f, HideDuration = 0.15f, FromScale = 1f, Fades = true };
    [Tooltip("Feed lines such as the loot log: no cascade delay, so a new line shows at once, and a slow exit, so expiring lines fade rather than blink out.")]
    [SerializeField] private Entrance feed = new Entrance { Duration = 0.3f, HideDuration = 0.5f, SlideDistance = 12f, FromScale = 1f, Fades = true, Overshoots = true };

    [Header("Cascades (UIStaggerChildren)")]
    [SerializeField] private Cascade slots = new Cascade { StartDelay = 0.1f, Interval = 0.03f, Duration = 0.25f, FromScale = 0f };
    [SerializeField] private Cascade rows = new Cascade { StartDelay = 0.1f, Interval = 0.05f, Duration = 0.3f, FromScale = 0f };

    [Header("Punches (UIPunch)")]
    [SerializeField] private Punch nudge = new Punch { Strength = 12f, Frequency = 5f, Damping = 0.35f, FlashDuration = 0.6f };
    [SerializeField] private Punch celebrate = new Punch { Strength = 22f, Frequency = 4.5f, Damping = 0.3f, FlashDuration = 0.9f };

    [Header("Curves")]
    [Tooltip("For entrances that overshoot. Going above 1 pops past the resting place, then settles.")]
    [SerializeField] private AnimationCurve overshootCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3.2f), new Keyframe(0.6f, 1.06f), new Keyframe(1f, 1f));
    [Tooltip("For fades, exits and entrances that don't overshoot.")]
    [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("For cascades; a bigger pop than entrances, like inventory slots.")]
    [SerializeField] private AnimationCurve cascadeCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3.2f), new Keyframe(0.6f, 1.12f), new Keyframe(1f, 1f));

    public AnimationCurve OvershootCurve => overshootCurve;
    public AnimationCurve EaseCurve => easeCurve;
    public AnimationCurve CascadeCurve => cascadeCurve;

    /// <remarks>Custom has no values here; callers use their own.</remarks>
    public Entrance GetEntrance(UIEntranceRole role) => role switch
    {
        UIEntranceRole.Window => window,
        UIEntranceRole.Page => page,
        UIEntranceRole.Row => row,
        UIEntranceRole.Pop => pop,
        UIEntranceRole.Fade => fade,
        UIEntranceRole.Feed => feed,
        _ => default,
    };

    public Cascade GetCascade(UICascadeRole role) => role switch
    {
        UICascadeRole.Slots => slots,
        UICascadeRole.Rows => rows,
        _ => default,
    };

    public Punch GetPunch(UIPunchRole role) => role switch
    {
        UIPunchRole.Nudge => nudge,
        UIPunchRole.Celebrate => celebrate,
        _ => default,
    };

    /// <summary>The offset an object starts at to slide in from a side: "Below" starts lower, then rises.</summary>
    public Vector2 GetSlideOffset(UISlideFrom from, float distance) => from switch
    {
        UISlideFrom.Below => new Vector2(0f, -distance),
        UISlideFrom.Above => new Vector2(0f, distance),
        UISlideFrom.Left => new Vector2(-distance, 0f),
        UISlideFrom.Right => new Vector2(distance, 0f),
        _ => Vector2.zero,
    };
}
