namespace Blobbity.Player.Tests
{

using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RulesDeckPlayModeTests : TableSessionFixture
{
    private RulesDeck Deck => _root.GetComponent<TableView>().Rules;

    [Test]
    public void SetupRules_OpensOnTheFirstPage_AndNextWalksEveryPageToDone()
    {
        NewTable();

        LiveButton("Rules").onClick.Invoke();

        Assert.That(Deck.IsOpen, Is.True);
        Assert.That(Deck.Page, Is.EqualTo(0));
        Assert.That(LiveButton("RulesBack").interactable, Is.False, "there is no page before the first");
        for (var page = 1; page < RulesDeck.PageCount; page++)
        {
            LiveButton("RulesNext").onClick.Invoke();
            Assert.That(Deck.Page, Is.EqualTo(page));
            Assert.That(LiveRect("RulesPicture").childCount, Is.GreaterThan(0), "page " + page + " has a picture");
            Assert.That(LiveButton("RulesBack").interactable, Is.True);
        }

        Assert.That(Caption("RulesNext"), Is.EqualTo("Done"));
        LiveButton("RulesNext").onClick.Invoke();
        Assert.That(Deck.IsOpen, Is.False, "Done on the last page closes the deck");
        Assert.That(LiveButton("Start"), Is.Not.Null, "setup is still there");
        LiveButton("Rules").onClick.Invoke();
        Assert.That(Deck.Page, Is.EqualTo(0), "after Done the deck starts again from the first page");
    }

    [Test]
    public void SwipingLeftAndRight_TurnsThePage_AndStopsAtEitherEnd()
    {
        NewTable();
        LiveButton("Rules").onClick.Invoke();
        var swipe = LiveRect("RulesDeck").GetComponentInChildren<Swipe>();

        SwipeBy(swipe, 0.3f);
        Assert.That(Deck.Page, Is.EqualTo(0), "a swipe right on the first page stays put");
        SwipeBy(swipe, -0.3f);
        Assert.That(Deck.Page, Is.EqualTo(1), "a swipe left goes on");
        SwipeBy(swipe, -0.02f);
        Assert.That(Deck.Page, Is.EqualTo(1), "a short drag is not a swipe");
        SwipeBy(swipe, 0.3f);
        Assert.That(Deck.Page, Is.EqualTo(0), "a swipe right goes back");
    }

    [Test]
    public void RulesDuringPlay_CloseLeavesTheGameAsItWas()
    {
        var table = BeginHumanTable(LongRowSetup());
        var before = table.Snapshot;

        LiveButton("RulesHelp").onClick.Invoke();
        Assert.That(Deck.IsOpen, Is.True);
        Assert.That(LiveRect("RulesDeck").GetSiblingIndex(), Is.EqualTo(LiveRect("RulesDeck").parent.childCount - 1), "the deck draws over the table");
        LiveButton("RulesNext").onClick.Invoke();
        LiveButton("CloseRules").onClick.Invoke();

        Assert.That(Deck.IsOpen, Is.False);
        Assert.That(FindRect("Play").gameObject.activeSelf, Is.True);
        Assert.That(table.Snapshot, Is.SameAs(before));

        LiveButton("RulesHelp").onClick.Invoke();
        Assert.That(Deck.Page, Is.EqualTo(1), "the deck reopens on the page last read");
    }

    [Test]
    public void TheGoalPage_ShowsTheWinCountOfTheGameBeingPlayed()
    {
        var table = NewTable();
        LiveButton("Rules").onClick.Invoke();
        Assert.That(FindText("RulesBody").text, Does.Contain(Lang.Count("rules.win", OrdinaryCatalog.ClaimsRequiredToWin)), "from setup, the ordinary count");
        LiveButton("CloseRules").onClick.Invoke();

        LiveButton("LearnToPlay").onClick.Invoke();
        table.ConfirmIncomingSeat();
        LiveButton("RulesHelp").onClick.Invoke();
        Assert.That(FindText("RulesBody").text, Does.Contain(Lang.Count("rules.win", 3)), "the lesson is won with three claims");
    }

    private static void SwipeBy(Swipe swipe, float shareOfWidth)
    {
        var start = new Vector2(Screen.width / 2f, Screen.height / 2f);
        var drag = new PointerEventData(EventSystem.current)
        {
            pressPosition = start,
            position = start + new Vector2(shareOfWidth * Screen.width, 0f),
        };
        swipe.OnEndDrag(drag);
    }

    private string Caption(string button) => Ui.CaptionOf(LiveButton(button)).text;
}
}
