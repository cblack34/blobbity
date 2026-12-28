namespace Blobbity.Player.Tests
{

using System.Collections;
using Blobbity.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class AboutPanelPlayModeTests : TableSessionFixture
{
    private AboutPanel Panel => _root.GetComponent<TableView>().About;

    [Test]
    public void SetupAbout_OpensThePanelWithTheVersion_AndCloseClosesIt()
    {
        NewTable();
        Assert.That(Panel.IsOpen, Is.False);

        LiveButton("About").onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.True);
        Assert.That(FindText("AboutVersion", LiveRect("AboutPanel")).text, Does.Contain(Application.version));
        Assert.That(LiveRect("AboutPanel").Find("Panel").GetComponent<Image>().raycastTarget, Is.True, "a tap inside the panel does not reach the dim");
        LiveButton("AboutClose").onClick.Invoke();
        Assert.That(Panel.IsOpen, Is.False);
        Assert.That(LiveButton("Start"), Is.Not.Null, "setup is still there");
    }

    [Test]
    public void TheAboutButton_IsAtLeastATapTall()
    {
        NewTable();

        Assert.That(LiveRect("About").rect.height, Is.GreaterThanOrEqualTo(120f));
    }

    [Test]
    public void TheAboutButton_SitsInsideTheSetupPanel_AboveTheFooterButtons()
    {
        NewTable();
        LiveButton("Seats4").onClick.Invoke();
        Canvas.ForceUpdateCanvases();

        var panel = new Vector3[4];
        var about = new Vector3[4];
        var start = new Vector3[4];
        LiveRect("Panel").GetWorldCorners(panel);
        LiveRect("About").GetWorldCorners(about);
        LiveRect("Start").GetWorldCorners(start);
        Assert.That(about[0].y, Is.GreaterThan(start[1].y), "About is above the footer buttons, so it cannot cover Sound");
        Assert.That(about[1].y, Is.LessThanOrEqualTo(panel[1].y), "About is inside the setup panel");
    }

    [Test]
    public void TheAboutButton_LeavesHalfTheWordmarkHeightClearBesideIt()
    {
        NewTable();
        Canvas.ForceUpdateCanvases();

        var title = new Vector3[4];
        var about = new Vector3[4];
        LiveRect("Title").GetWorldCorners(title);
        LiveRect("About").GetWorldCorners(about);
        var height = title[1].y - title[0].y;
        var sprite = LiveRect("Title").GetComponent<Image>().sprite;
        var drawnWidth = Mathf.Min(title[2].x - title[0].x, height * sprite.rect.width / sprite.rect.height);
        var wordmarkRight = ((title[0].x + title[2].x) / 2f) + (drawnWidth / 2f);
        Assert.That(about[0].x - wordmarkRight, Is.GreaterThanOrEqualTo(height / 2f), "the brand guide asks for half the wordmark's height clear on every side");
        Assert.That(LiveRect("About").rect.width, Is.GreaterThanOrEqualTo(120f));
    }

    [Test]
    public void ATapOnTheDim_ClosesThePanel()
    {
        NewTable();
        LiveButton("About").onClick.Invoke();

        LiveRect("AboutPanel").Find("Dim").GetComponent<Button>().onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.False);
    }

    [UnityTest]
    public IEnumerator Escape_ClosesThePanel()
    {
        var table = NewTable();
        LiveButton("About").onClick.Invoke();
        yield return WithLiveInput<Keyboard>(table, PressEscape);
        Assert.That(Panel.IsOpen, Is.False);
    }

    private IEnumerator PressEscape(Camera camera, Keyboard keyboard)
    {
        Assert.That(Panel.IsOpen, Is.True);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        yield return null;
        yield return null;
    }
}
}
