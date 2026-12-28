namespace Blobbity.Player.Tests
{

using System.Collections.Generic;
using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The power splash: when a drawn tile's powers are announced, what it waits for, what it blocks, and when it plays again. Splashes play for real here.
public class TableSessionSplashPlayModeTests : TableSessionFixture
{
    protected override bool RecapsPlayInstantly => false;

    [Test]
    public void ADrawnPowerTile_SplashesOnceItsHolderCanAct_NotBehindTheHandOffCover()
    {
        var table = NewTable();
        table.Begin(TableStart.PassAndPlayDraft(), RotateSetup());
        var recap = RecapOf();
        Assert.That(table.Snapshot.ConcealVisible, Is.True);
        Assert.That(recap.IsPlaying, Is.False, "the device is not yet in the player's hands");

        table.ConfirmIncomingSeat();

        Assert.That(recap.IsPlaying, Is.True);
        Assert.That(recap.Count, Is.EqualTo(1));
        Assert.That(recap.Caption, Is.EqualTo("You got a rotate!"));
        Assert.That(FindText("Heading").text, Is.EqualTo("You got a rotate!"));
        Assert.That(FindText("Status").text, Is.Empty, "the instruction waits, as in a recap");
        Assert.That(LiveRect("SplashBadge"), Is.Not.Null);
        Assert.That(table.Snapshot.Recap, Is.Empty, "a splash is not a recap");

        LiveButton("RecapSkip").onClick.Invoke();

        Assert.That(recap.IsPlaying, Is.False);
        Assert.That(LiveRect("SplashBadge"), Is.Null);
        Assert.That(LiveRect("RecapOverlay"), Is.Null, "the overlay closed");
        Assert.That(FindText("Heading").text, Is.EqualTo("Seat 1’s turn!"), "the heading goes back to the turn");
        Assert.That(FindText("Status").text, Is.Not.Empty, "and so does the instruction");
    }

    [Test]
    public void AStackTile_SplashesToo()
    {
        BeginHumanTable(StackSetup());

        Assert.That(RecapOf().Caption, Is.EqualTo("You got a stack!"));
        Assert.That(LiveRect("SplashBadge"), Is.Not.Null);
    }

    [Test]
    public void ASplashThatCannotBeDrawn_IsLogged_AndEndsWithTheTableTakingInputAgain()
    {
        var table = NewTable();
        var recap = RecapOf();
        recap.BeginSplash = _ => throw new InvalidOperationException("cannot draw this");
        LogAssert.Expect(LogType.Exception, new Regex("cannot draw this"));
        table.Begin(TableStart.PassAndPlayDraft(), RotateSetup());

        table.ConfirmIncomingSeat();

        Assert.That(recap.IsPlaying, Is.True, "held briefly, unseen");
        Assert.That(LiveRect("SplashBadge"), Is.Null);
        recap.Tick(1f);
        Assert.That(recap.IsPlaying, Is.False);
        Assert.That(LiveRect("RecapOverlay"), Is.Null);
        table.SetQuarterTurns(1);
        Assert.That(table.Snapshot.QuarterTurns, Is.EqualTo(1));
        Assert.That(FindText("Status").text, Is.Not.Empty);
    }

    [Test]
    public void APowerTileThatComesBackAfterAnotherTile_SplashesAgain()
    {
        var view = NewViewOnly();
        view.Recap.PlaysInstantly = false;
        var power = StartedTable(RotateSetup()).Snapshot;
        var plain = StartedTable(SetupFrom(BlankTile("start"), BlankTile("one"), BlankTile("two"))).Snapshot;

        view.Render(power);
        Assert.That(view.Recap.IsPlaying, Is.True);
        LiveButton("RecapSkip").onClick.Invoke();
        view.Render(power);
        Assert.That(view.Recap.IsPlaying, Is.False, "the same tile is not announced twice running");

        view.Render(plain);
        Assert.That(view.Recap.IsPlaying, Is.False);

        view.Render(StartedTable(RotateSetup()).Snapshot);
        Assert.That(view.Recap.IsPlaying, Is.True, "the same tile, seen again after another");
    }

    [Test]
    public void APlainTile_DoesNotSplash()
    {
        BeginHumanTable(SetupFrom(BlankTile("start"), BlankTile("one"), BlankTile("two")));

        Assert.That(RecapOf().IsPlaying, Is.False);
        Assert.That(LiveRect("SplashBadge"), Is.Null);
    }

    [Test]
    public void APowerLeftOutOfPlay_DoesNotSplash()
    {
        var setup = RotateSetup();
        BeginHumanTable(new GameSetup(
            setup.SeatsInTurnOrder, setup.FirstSeat, setup.Colors,
            new[] { OrdinaryCatalog.Blank, OrdinaryCatalog.Stack, OrdinaryCatalog.Bounce },
            setup.ActivePatterns, setup.ClaimsRequiredToWin, setup.BlobbityDeck, setup.MatchDeck));

        Assert.That(RecapOf().IsPlaying, Is.False, "rotate is not in play, so its cell is a blank");
        Assert.That(LiveRect("SplashBadge"), Is.Null);
    }

    [Test]
    public void TwoCellsOfOnePower_SplashOnce()
    {
        BeginHumanTable(SetupWith(new Tile(new TileId("twin"), Cell.Symbol(OrdinaryCatalog.Rotate), Cell.Symbol(OrdinaryCatalog.Rotate), Cell.Symbol(OrdinaryCatalog.Blank), Cell.Symbol(OrdinaryCatalog.Blank))));

        Assert.That(RecapOf().Count, Is.EqualTo(1), "one splash per kind");
        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(RecapOf().IsPlaying, Is.False);
    }

    // The rules stop on a tile showing two different powers, so no game reaches this through play; the queue is fed by hand.
    [Test]
    public void TwoPowers_SplashInTheOrderGiven_AndATapSkipsOnlyTheOneOnScreen()
    {
        BeginHumanTable(SetupFrom(BlankTile("start"), BlankTile("one"), BlankTile("two")));
        var recap = RecapOf();
        var corners = (new Vector3(100f, 100f), new Vector3(180f, 180f));

        recap.PlaySplashes(new[] { new PowerSpot(OrdinaryCatalog.Rotate, corners.Item1, corners.Item2), new PowerSpot(OrdinaryCatalog.Bounce, corners.Item1, corners.Item2) });

        Assert.That(recap.Count, Is.EqualTo(2));
        Assert.That(recap.Caption, Is.EqualTo("You got a rotate!"));
        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(recap.IsPlaying, Is.True, "a tap skips only the splash on screen");
        Assert.That(recap.Index, Is.EqualTo(1));
        Assert.That(FindText("Heading").text, Is.EqualTo("You got a bounce!"));
        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(recap.IsPlaying, Is.False);
    }

    [Test]
    public void ATileTheRulesStopOn_DoesNotSplash()
    {
        var table = BeginHumanTable(MixedSetup());

        Assert.That(table.Snapshot.CanAct, Is.False);
        Assert.That(RecapOf().IsPlaying, Is.False);
    }

    [Test]
    public void ASplashLeftAlone_GrowsOutToTheMiddleSpinning_ThenLandsOnItsSlotOnThePowerBar_InAboutASecond()
    {
        BeginHumanTable(RotateSetup());
        var recap = RecapOf();
        var screen = LiveRect("RecapScreen");
        var badge = LiveRect("SplashBadge");
        var start = badge.anchoredPosition;
        var startSize = badge.sizeDelta.x;
        Assert.That(startSize, Is.GreaterThan(1f));
        var cell = _root.GetComponentsInChildren<RectTransform>(false).First(rect => rect.name == TilePainter.CellName(0, 0) && IsUnder(rect, "Pending"));
        Assert.That(Vector2.Distance(start, OnScreen(screen, cell).Centre), Is.LessThan(1f), "it pops up from the power's cell on the tray");
        var (slotCentre, slotSize) = OnScreen(screen, (RectTransform)LiveRect(PowerBar.SlotPrefix + "rotate").Find(PowerBar.BadgeName));

        recap.Tick(0.25f);
        Assert.That(badge.localScale.x, Is.GreaterThan(1.2f));
        Assert.That(badge.localRotation, Is.Not.EqualTo(Quaternion.identity), "it spins");
        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.False, "the slot waits for it");

        recap.Tick(0.25f);
        Assert.That(badge.anchoredPosition.magnitude, Is.LessThan(2f), "at the middle of the table");
        Assert.That(badge.localScale.x, Is.EqualTo(SplashAnimation.PeakScale).Within(0.01f));

        recap.Tick(0.49f);
        Assert.That(recap.IsPlaying, Is.True);
        Assert.That(Vector2.Distance(badge.anchoredPosition, slotCentre), Is.LessThan(slotSize * 0.1f), "on its slot");
        Assert.That(badge.sizeDelta.x * badge.localScale.x, Is.EqualTo(slotSize).Within(slotSize * 0.1f), "the slot's size");
        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.False, "still on its way");

        recap.Tick(0.02f);
        Assert.That(recap.IsPlaying, Is.False);
        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.True, "it lit up as it landed");
        Assert.That(LiveRect("SplashBadge"), Is.Null);
    }

    [Test]
    public void AfterTheFlight_NoPowerIconIsLeftOnTheDrawnTile_OrOnATilePlaced()
    {
        var table = BeginHumanTable(BounceSetup());
        Assert.That(RecapOf().IsPlaying, Is.True);
        Assert.That(BadgesOffTheBar(), Is.Zero, "the tile has none even as the splash pops up");

        RecapOf().Tick(1.1f);
        Assert.That(RecapOf().IsPlaying, Is.False);
        Assert.That(IsLit(OrdinaryCatalog.Bounce), Is.True);
        Assert.That(BadgesOffTheBar(), Is.Zero, "the drawn tile");

        PlaceRightmost(table, true);
        Assert.That(table.Snapshot.View.Board.Tiles.Count, Is.EqualTo(2));
        Assert.That(BadgesOffTheBar(), Is.Zero, "the placed tile");
    }

    [Test]
    public void ASplashSkippedMidFlight_LightsItsSlotAtOnce_WithNoIconOnTheTile()
    {
        BeginHumanTable(RotateSetup());
        RecapOf().Tick(0.2f);
        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.False);

        LiveButton("RecapSkip").onClick.Invoke();

        Assert.That(RecapOf().IsPlaying, Is.False);
        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.True);
        Assert.That(BadgesOffTheBar(), Is.Zero);
    }

    [Test]
    public void ASplashThatCannotBeDrawn_StillLightsItsSlot()
    {
        var table = NewTable();
        RecapOf().BeginSplash = _ => throw new InvalidOperationException("cannot draw this");
        LogAssert.Expect(LogType.Exception, new Regex("cannot draw this"));
        table.Begin(TableStart.PassAndPlayDraft(), RotateSetup());

        table.ConfirmIncomingSeat();
        RecapOf().Tick(1f);

        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.True);
        Assert.That(BadgesOffTheBar(), Is.Zero);
    }

    [Test]
    public void WhenPlayIsInstant_TheSlotIsLitAtOnce_AndTheTileHasNoIcon()
    {
        var table = NewTable();
        RecapOf().PlaysInstantly = true;
        table.Begin(TableStart.PassAndPlayDraft(), RotateSetup());

        table.ConfirmIncomingSeat();

        Assert.That(IsLit(OrdinaryCatalog.Rotate), Is.True);
        Assert.That(BadgesOffTheBar(), Is.Zero);
    }

    [Test]
    public void TheSplashWaitsForTheRecap_ThenPlaysBeforeTheHolderCanAct()
    {
        var table = BeginHumanTable(BounceBoardSetup());
        var recap = RecapOf();
        PlaceRightmost(table, false);
        Assert.That(recap.IsPlaying, Is.True, "the outgoing player's recap");
        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(recap.IsPlaying, Is.False);
        Assert.That(table.Snapshot.ConcealVisible, Is.True);
        Assert.That(LiveRect("SplashBadge"), Is.Null, "nothing behind the hand-off cover");

        table.ConfirmIncomingSeat();

        Assert.That(recap.IsPlaying, Is.True);
        Assert.That(recap.Caption, Is.EqualTo("Seat 1 places a tile"), "the recap first");
        Assert.That(LiveRect("SplashBadge"), Is.Null);
        Assert.That(table.Snapshot.Recap, Is.Not.Empty);

        LiveButton("RecapSkip").onClick.Invoke();

        Assert.That(table.Snapshot.Recap, Is.Empty, "the recap was acknowledged once it ended");
        Assert.That(recap.IsPlaying, Is.True);
        Assert.That(recap.Caption, Is.EqualTo("You got a bounce!"));
        Assert.That(LiveRect("SplashBadge"), Is.Not.Null);
        Assert.That(FindText("Notice").text, Does.StartWith("Seat 1 placed a tile"), "the recap's line stays");
        Assert.That(table.Snapshot.CanAct, Is.True);

        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(recap.IsPlaying, Is.False);
        Assert.That(table.Snapshot.Recap, Is.Empty);
    }

    [Test]
    public void WhileASplashPlays_TheTableTakesNoInput()
    {
        var table = BeginHumanTable(RotateSetup());
        var before = CellsOf(table.Snapshot.View);
        var spot = table.Snapshot.LegalPlacements.First();

        table.SetQuarterTurns(1);
        table.Place(spot.TileX, spot.TileY);
        table.ConfirmIncomingSeat();

        Assert.That(table.Snapshot.QuarterTurns, Is.EqualTo(0));
        Assert.That(CellsOf(table.Snapshot.View), Is.EqualTo(before));
        Assert.That(RecapOf().IsPlaying, Is.True);
        var skip = LiveRect("RecapOverlay");
        Assert.That(skip.GetSiblingIndex(), Is.EqualTo(skip.parent.childCount - 1), "the skip layer is over everything");
        Assert.That(LiveButton("RecapSkip"), Is.Not.Null);
    }

    [Test]
    public void ARenderOrASpin_DoesNotPlayTheSplashAgain_ButANewGameDoes()
    {
        var table = BeginHumanTable(RotateSetup());
        LiveButton("RecapSkip").onClick.Invoke();
        var view = _root.GetComponent<TableView>();

        table.SetQuarterTurns(1);
        view.RenderCurrentSnapshot();
        view.Render(table.Snapshot);
        LiveButton("Target0_0").onClick.Invoke();
        LiveButton("Cancel").onClick.Invoke();

        Assert.That(RecapOf().IsPlaying, Is.False, "announced once");

        table.Begin(TableStart.PassAndPlayDraft(), RotateSetup());
        table.ConfirmIncomingSeat();

        Assert.That(RecapOf().IsPlaying, Is.True, "the same tile in a new game");
    }

    [Test]
    public void AnAiSeatsPowerTile_NeverSplashes()
    {
        var table = NewTable();
        table.Begin(TableStart.HumanThenAi(), SetupFrom(BlankTile("start"), BlankTile("one"), new Tile(new TileId("ai"), Cell.Symbol(OrdinaryCatalog.Rotate), Cell.Symbol(OrdinaryCatalog.Blank), Cell.Symbol(OrdinaryCatalog.Blank), Cell.Symbol(OrdinaryCatalog.Blank)), BlankTile("two"), BlankTile("pad")));
        table.ConfirmIncomingSeat();
        var recap = RecapOf();
        var spot = table.Snapshot.LegalPlacements.First();

        table.Place(spot.TileX, spot.TileY);

        var captions = new List<string>();
        while (recap.IsPlaying)
        {
            captions.Add(recap.Caption);
            LiveButton("RecapSkip").onClick.Invoke();
        }

        Assert.That(captions.Count, Is.GreaterThanOrEqualTo(2), "the human's placement and the AI's turn");
        Assert.That(captions.Any(caption => caption.StartsWith("You got")), Is.False, string.Join(" | ", captions));
        Assert.That(LiveRect("SplashBadge"), Is.Null);
    }

    [Test]
    public void WhenPlayIsInstant_ASplashIsOverAtOnce_AndTheTableTakesInput()
    {
        var table = NewTable();
        RecapOf().PlaysInstantly = true;
        table.Begin(TableStart.PassAndPlayDraft(), RotateSetup());

        table.ConfirmIncomingSeat();

        Assert.That(RecapOf().IsPlaying, Is.False);
        Assert.That(LiveRect("SplashBadge"), Is.Null);
        table.SetQuarterTurns(1);
        Assert.That(table.Snapshot.QuarterTurns, Is.EqualTo(1));
    }

    // rect's centre and width in screen's own units.
    private static (Vector2 Centre, float Size) OnScreen(RectTransform screen, RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 low = screen.InverseTransformPoint(corners[0]);
        Vector2 high = screen.InverseTransformPoint(corners[2]);
        return ((low + high) / 2f, high.x - low.x);
    }

    private RecapPlayer RecapOf() => _root.GetComponent<TableView>().Recap;

    // The first seat places a tile at the rightmost legal spot; a recap and the hand-off cover follow.
    private void PlaceRightmost(TableSession table, bool skipRecap)
    {
        var spot = table.Snapshot.LegalPlacements.OrderByDescending(slot => slot.TileX).First();
        table.Place(spot.TileX, spot.TileY);
        if (skipRecap)
        {
            SkipTheWholeRecap();
        }
    }
}
}
