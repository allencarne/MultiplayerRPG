using NUnit.Framework;

public class TooltipControlNamesTests
{
    private readonly TooltipControlNames names = new TooltipControlNames();

    [Test]
    public void GetName_MouseUsesMouseWords()
    {
        Assert.AreEqual(TooltipControlNames.LeftClick, names.GetName(TooltipControl.LeftClick, false, "A", "B"));
        Assert.AreEqual(TooltipControlNames.RightClick, names.GetName(TooltipControl.RightClick, false, "A", "B"));
        Assert.AreEqual(TooltipControlNames.Drag, names.GetName(TooltipControl.Drag, false, "A", "B"));
    }

    [Test]
    public void GetName_GamepadUsesSubmitAndCancel()
    {
        Assert.AreEqual("A", names.GetName(TooltipControl.LeftClick, true, "A", "B"));
        Assert.AreEqual("B", names.GetName(TooltipControl.RightClick, true, "A", "B"));
    }

    [Test]
    public void GetName_GamepadCannotDrag()
    {
        Assert.IsNull(names.GetName(TooltipControl.Drag, true, "A", "B"));
    }

    [Test]
    public void GetName_GamepadWithoutBindingNamesFallsBack()
    {
        Assert.AreEqual(TooltipControlNames.SubmitFallback, names.GetName(TooltipControl.LeftClick, true, null, ""));
        Assert.AreEqual(TooltipControlNames.CancelFallback, names.GetName(TooltipControl.RightClick, true, null, ""));
    }

    [Test]
    public void GetName_NoneHasNoName()
    {
        Assert.IsNull(names.GetName(TooltipControl.None, false, "A", "B"));
    }
}
