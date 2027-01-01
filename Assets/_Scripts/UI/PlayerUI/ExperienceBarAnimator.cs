using System;

/// <summary>
/// The experience bar's motion: the fill chases the player's progress, straight across level-ups, and
/// reports each level it passes so the bar can flash.
/// </summary>
/// <remarks>
/// Progress is in levels (see ExperienceProgressRules): 4.25 is level 4, a quarter full.
/// - A gain shows at once as the pending band; after a short pause the fill sweeps up to it, fast for
///   big gains and never slower than a minimum speed.
/// - A gain worth many levels skips ahead, so the bar never animates for long. The skipped levels are
///   still reported, so nothing is missed.
/// - Progress that goes down (a death penalty, a reset) snaps there: there's nothing to celebrate.
/// Plain C#: the view calls Advance each frame with the frame time and draws the result.
/// </remarks>
public class ExperienceBarAnimator
{
    private const float Settled = 0.0001f;

    private readonly float minSpeed;
    private readonly float catchUpRate;
    private readonly float startDelay;
    private readonly int maxAnimatedLevels;

    private bool hasTarget;
    private float delayLeft;
    private int skippedCrossings;

    /// <param name="minSpeed">The slowest the fill moves, in levels per second.</param>
    /// <param name="catchUpRate">How much faster it moves per level still to go, so big gains don't drag.</param>
    /// <param name="startDelay">Seconds the pending band shows alone before the fill starts.</param>
    /// <param name="maxAnimatedLevels">The most levels animated for one gain; more are skipped.</param>
    public ExperienceBarAnimator(float minSpeed = 0.35f, float catchUpRate = 2.2f, float startDelay = 0.15f, int maxAnimatedLevels = 3)
    {
        this.minSpeed = Math.Max(0.01f, minSpeed);
        this.catchUpRate = Math.Max(0f, catchUpRate);
        this.startDelay = Math.Max(0f, startDelay);
        this.maxAnimatedLevels = Math.Max(1, maxAnimatedLevels);
    }

    /// <summary>Where the fill is drawn now, in levels.</summary>
    public float Displayed { get; private set; }

    /// <summary>Where the player's progress really is, in levels.</summary>
    public float Target { get; private set; }

    public bool IsAnimating => Target - Displayed > Settled;

    /// <summary>The level the bar is drawing, which trails the player's real level during a level-up.</summary>
    public int DisplayedLevel => (int)Math.Floor(Displayed);

    /// <summary>How full the bar is drawn, 0 to 1.</summary>
    public float Fill => Displayed - DisplayedLevel;

    /// <summary>How far the pending band reaches, 0 to 1: the whole bar when the target is in a later level.</summary>
    public float PendingFill => Target >= DisplayedLevel + 1 ? 1f : Math.Max(Fill, Target - DisplayedLevel);

    /// <summary>The player's progress changed. The first call places the bar without animating.</summary>
    public void SetTarget(float progress)
    {
        if (!hasTarget || progress < Displayed - Settled)
        {
            SnapTo(progress);
            return;
        }
        if (!IsAnimating) delayLeft = startDelay;
        Target = progress;
        SkipExtraLevels();
    }

    /// <summary>Moves the fill on by one frame.</summary>
    /// <returns>How many level-ups the fill passed this frame, including skipped ones.</returns>
    public int Advance(float deltaTime)
    {
        int crossings = skippedCrossings;
        skippedCrossings = 0;
        if (!IsAnimating) return crossings;
        if (delayLeft > 0f)
        {
            delayLeft -= deltaTime;
            return crossings;
        }
        int levelBefore = DisplayedLevel;
        float speed = Math.Max(minSpeed, (Target - Displayed) * catchUpRate);
        Displayed = Math.Min(Target, Displayed + speed * Math.Max(0f, deltaTime));
        if (Target - Displayed <= Settled) Displayed = Target;
        return crossings + DisplayedLevel - levelBefore;
    }

    private void SnapTo(float progress)
    {
        hasTarget = true;
        Target = progress;
        Displayed = progress;
        delayLeft = 0f;
        skippedCrossings = 0;
    }

    // Keeps the animation short: starts the fill no more than maxAnimatedLevels behind, at the same point in its level.
    private void SkipExtraLevels()
    {
        if (Target - Displayed <= maxAnimatedLevels) return;
        int levelBefore = DisplayedLevel;
        Displayed = Target - maxAnimatedLevels;
        skippedCrossings += DisplayedLevel - levelBefore;
    }
}
