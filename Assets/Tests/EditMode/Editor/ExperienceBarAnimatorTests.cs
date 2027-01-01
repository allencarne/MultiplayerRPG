using NUnit.Framework;

public class ExperienceBarAnimatorTests
{
    private const float Frame = 1f / 60f;

    // No pause before the sweep unless a test asks for one, so frame counts stay simple.
    private ExperienceBarAnimator CreateAnimator(float startDelay = 0f, int maxAnimatedLevels = 3)
    {
        return new ExperienceBarAnimator(minSpeed: 0.5f, catchUpRate: 2f, startDelay: startDelay, maxAnimatedLevels: maxAnimatedLevels);
    }

    // Runs frames until the fill settles, adding up the level-ups it reports.
    private int RunToEnd(ExperienceBarAnimator animator, int maxFrames = 2000)
    {
        int crossings = 0;
        for (int i = 0; i < maxFrames; i++)
        {
            crossings += animator.Advance(Frame);
            if (!animator.IsAnimating) break;
        }
        crossings += animator.Advance(Frame);
        return crossings;
    }

    [Test]
    public void FirstTarget_PlacesTheBarWithoutAnimating()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.3f);

        Assert.IsFalse(animator.IsAnimating);
        Assert.AreEqual(4, animator.DisplayedLevel);
        Assert.AreEqual(0.3f, animator.Fill, 0.0001f);
        Assert.AreEqual(0, animator.Advance(Frame));
    }

    [Test]
    public void Gain_ShowsThePendingBandAtOnce_ThenTheFillSweepsUpToIt()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.2f);
        animator.SetTarget(4.6f);

        Assert.AreEqual(0.2f, animator.Fill, 0.0001f, "The fill hasn't moved yet.");
        Assert.AreEqual(0.6f, animator.PendingFill, 0.0001f, "The gain shows straight away.");

        animator.Advance(Frame);
        Assert.Greater(animator.Fill, 0.2f);
        Assert.Less(animator.Fill, 0.6f);

        Assert.AreEqual(0, RunToEnd(animator));
        Assert.AreEqual(0.6f, animator.Fill, 0.0001f);
        Assert.AreEqual(animator.Fill, animator.PendingFill, 0.0001f);
    }

    [Test]
    public void Gain_WaitsTheStartDelayBeforeSweeping()
    {
        ExperienceBarAnimator animator = CreateAnimator(startDelay: 0.1f);
        animator.SetTarget(4.2f);
        animator.SetTarget(4.6f);

        animator.Advance(0.05f);
        Assert.AreEqual(0.2f, animator.Fill, 0.0001f);
        animator.Advance(0.06f);
        animator.Advance(Frame);
        Assert.Greater(animator.Fill, 0.2f);
    }

    [Test]
    public void GainDuringASweep_KeepsGoingWithoutPausingAgain()
    {
        ExperienceBarAnimator animator = CreateAnimator(startDelay: 0.1f);
        animator.SetTarget(4.2f);
        animator.SetTarget(4.4f);
        animator.Advance(0.2f);
        animator.Advance(Frame);
        float fillBefore = animator.Fill;

        animator.SetTarget(4.8f);
        animator.Advance(Frame);

        Assert.Greater(animator.Fill, fillBefore, "No second pause mid-sweep.");
    }

    [Test]
    public void LevelUp_ReportsOneCrossing_AndCarriesTheLeftover()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.8f);
        animator.SetTarget(5.3f);

        Assert.AreEqual(1f, animator.PendingFill, 0.0001f, "The band fills the bar while the target is in the next level.");
        Assert.AreEqual(1, RunToEnd(animator));
        Assert.AreEqual(5, animator.DisplayedLevel);
        Assert.AreEqual(0.3f, animator.Fill, 0.0001f);
    }

    [Test]
    public void LevelUp_ToExactlyZeroLeftover_StillCountsOnce()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.9f);
        animator.SetTarget(5f);

        Assert.AreEqual(1, RunToEnd(animator));
        Assert.AreEqual(5, animator.DisplayedLevel);
        Assert.AreEqual(0f, animator.Fill, 0.0001f);
    }

    [Test]
    public void TwoLevelGain_ReportsTwoCrossings()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.5f);
        animator.SetTarget(6.25f);

        Assert.AreEqual(2, RunToEnd(animator));
        Assert.AreEqual(6, animator.DisplayedLevel);
        Assert.AreEqual(0.25f, animator.Fill, 0.0001f);
    }

    [Test]
    public void HugeGain_SkipsAhead_ButStillReportsEveryLevel()
    {
        ExperienceBarAnimator animator = CreateAnimator(maxAnimatedLevels: 3);
        animator.SetTarget(2.5f);
        animator.SetTarget(12.5f);

        Assert.LessOrEqual(animator.Target - animator.Displayed, 3f + 0.0001f, "At most three levels left to animate.");
        Assert.AreEqual(10, RunToEnd(animator), "Every level-up is reported, skipped or not.");
        Assert.AreEqual(12, animator.DisplayedLevel);
        Assert.AreEqual(0.5f, animator.Fill, 0.0001f);
    }

    [Test]
    public void ProgressGoingDown_SnapsThere_WithoutACrossing()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(5.5f);
        animator.SetTarget(5.1f);

        Assert.IsFalse(animator.IsAnimating);
        Assert.AreEqual(0.1f, animator.Fill, 0.0001f);
        Assert.AreEqual(0, animator.Advance(Frame));
    }

    [Test]
    public void SameTargetAgain_ChangesNothing()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.5f);
        animator.SetTarget(4.5f);

        Assert.IsFalse(animator.IsAnimating);
        Assert.AreEqual(0, animator.Advance(Frame));
    }

    [Test]
    public void BigGains_FinishFasterThanTheMinimumSpeed()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(1f);
        animator.SetTarget(3f);

        int frames = 0;
        while (animator.IsAnimating && frames < 2000)
        {
            animator.Advance(Frame);
            frames++;
        }

        // Two levels at the 0.5 minimum alone would take four seconds.
        Assert.Less(frames * Frame, 3f);
    }

    [Test]
    public void LongFrame_NeverOvershootsTheTarget()
    {
        ExperienceBarAnimator animator = CreateAnimator();
        animator.SetTarget(4.2f);
        animator.SetTarget(4.4f);
        animator.Advance(10f);

        Assert.AreEqual(4.4f, animator.Displayed, 0.0001f);
        Assert.IsFalse(animator.IsAnimating);
    }
}
