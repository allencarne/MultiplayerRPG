using NUnit.Framework;
using UnityEngine;

public class UIMotionProfileTests
{
    private UIMotionProfile profile;

    [SetUp]
    public void CreateProfile() => profile = ScriptableObject.CreateInstance<UIMotionProfile>();

    [TearDown]
    public void DestroyProfile() => Object.DestroyImmediate(profile);

    [TestCase(UISlideFrom.Below, 0f, -6f)]
    [TestCase(UISlideFrom.Above, 0f, 6f)]
    [TestCase(UISlideFrom.Left, -6f, 0f)]
    [TestCase(UISlideFrom.Right, 6f, 0f)]
    [TestCase(UISlideFrom.None, 0f, 0f)]
    public void GetSlideOffset_StartsOnTheChosenSide(UISlideFrom from, float x, float y)
    {
        Assert.AreEqual(new Vector2(x, y), profile.GetSlideOffset(from, 6f));
    }

    [Test]
    public void GetEntrance_GivesEachRoleItsOwnShape()
    {
        Assert.Less(profile.GetEntrance(UIEntranceRole.Pop).FromScale, 0.5f, "Pop grows from small.");
        Assert.Less(profile.GetEntrance(UIEntranceRole.Window).FromScale, 1f, "Window grows a little.");
        Assert.AreEqual(1f, profile.GetEntrance(UIEntranceRole.Row).FromScale, "Rows only slide.");
        Assert.Greater(profile.GetEntrance(UIEntranceRole.Row).SlideDistance, 0f);
        Assert.AreEqual(0f, profile.GetEntrance(UIEntranceRole.Fade).SlideDistance, "Fade doesn't move.");
        Assert.IsTrue(profile.GetEntrance(UIEntranceRole.Fade).Fades);
    }

    [Test]
    public void EveryRole_HasATimingAboveZero()
    {
        foreach (UIEntranceRole role in new[] { UIEntranceRole.Window, UIEntranceRole.Page, UIEntranceRole.Row, UIEntranceRole.Pop, UIEntranceRole.Fade })
            Assert.Greater(profile.GetEntrance(role).Duration, 0f, role.ToString());
        foreach (UICascadeRole role in new[] { UICascadeRole.Slots, UICascadeRole.Rows })
            Assert.Greater(profile.GetCascade(role).Duration, 0f, role.ToString());
        foreach (UIPunchRole role in new[] { UIPunchRole.Nudge, UIPunchRole.Celebrate })
            Assert.Greater(profile.GetPunch(role).Strength, 0f, role.ToString());
    }

    [Test]
    public void Custom_HasNoValuesInTheProfile()
    {
        Assert.AreEqual(0f, profile.GetEntrance(UIEntranceRole.Custom).Duration);
        Assert.AreEqual(0f, profile.GetCascade(UICascadeRole.Custom).Duration);
        Assert.AreEqual(0f, profile.GetPunch(UIPunchRole.Custom).Strength);
    }

    [Test]
    public void Celebrate_PunchesHarderThanNudge()
    {
        Assert.Greater(profile.GetPunch(UIPunchRole.Celebrate).Strength, profile.GetPunch(UIPunchRole.Nudge).Strength);
    }
}
