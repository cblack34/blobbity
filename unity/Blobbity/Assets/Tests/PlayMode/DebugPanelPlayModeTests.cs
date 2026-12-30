namespace Blobbity.Player.Tests
{

using System.Collections.Generic;
using Blobbity.Player;
using NUnit.Framework;
using UnityEngine.UI;

public class DebugPanelPlayModeTests : TableSessionFixture
{
    private DebugPanel Panel => _root.GetComponent<TableView>().DebugMenu;

    [Test]
    public void TheDebugButton_IsHiddenOutsideADebugBuild()
    {
        DebugPanel.IsDebugBuild = () => false;
        NewTable();

        Assert.That(LiveRect("Debug"), Is.Null);
    }

    [Test]
    public void TheDebugButton_IsShownInADebugBuild_AtLeastATapTall()
    {
        DebugPanel.IsDebugBuild = () => true;
        NewTable();

        Assert.That(LiveRect("Debug").rect.height, Is.GreaterThanOrEqualTo(120f));
    }

    [Test]
    public void TheMenu_OpensWithHaptics_AndBackClosesIt()
    {
        DebugPanel.IsDebugBuild = () => true;
        NewTable();
        Assert.That(Panel.IsOpen, Is.False);

        LiveButton("Debug").onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.True);
        Assert.That(LiveButton("DebugHaptics"), Is.Not.Null);
        LiveButton("DebugBack").onClick.Invoke();
        Assert.That(Panel.IsOpen, Is.False);
        Assert.That(LiveButton("Start"), Is.Not.Null, "setup is still there");
    }

    [Test]
    public void TheHapticsScreen_BackReturnsToTheMenu()
    {
        DebugPanel.IsDebugBuild = () => true;
        NewTable();
        LiveButton("Debug").onClick.Invoke();
        LiveButton("DebugHaptics").onClick.Invoke();
        Assert.That(LiveRect("DebugLight"), Is.Not.Null);
        Assert.That(LiveRect("DebugHaptics"), Is.Null, "the menu's list is hidden on a screen");

        LiveButton("DebugHapticsBack").onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.True);
        Assert.That(LiveButton("DebugHaptics"), Is.Not.Null);
        Assert.That(LiveRect("DebugLight"), Is.Null);
    }

    [Test]
    public void EachHapticsButton_FiresItsStrengthOnTheDevice_EvenWithTheSwitchOff()
    {
        var fired = new List<HapticStrength>();
        Haptics.Device = fired.Add;
        Haptics.On = false;
        DebugPanel.IsDebugBuild = () => true;
        NewTable();
        LiveButton("Debug").onClick.Invoke();
        LiveButton("DebugHaptics").onClick.Invoke();

        LiveButton("DebugLight").onClick.Invoke();
        LiveButton("DebugStrong").onClick.Invoke();
        LiveButton("DebugWin").onClick.Invoke();

        Assert.That(fired, Is.EqualTo(new[] { HapticStrength.Light, HapticStrength.Strong, HapticStrength.Win }));
    }

    [Test]
    public void ATapOnTheDim_ClosesTheMenu()
    {
        DebugPanel.IsDebugBuild = () => true;
        NewTable();
        LiveButton("Debug").onClick.Invoke();

        LiveRect("DebugPanel").Find("Dim").GetComponent<Button>().onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.False);
    }
}
}
