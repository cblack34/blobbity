namespace Blobbity.Player.Tests
{

using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine.UI;

public class TutorialPlayModeTests : TableSessionFixture
{
    [Test]
    public void LearnToPlay_TeachesPlaceRotateStackBounceAndClaim_OfferingOnlyTheTaughtMove()
    {
        var table = NewTable();
        LiveButton("LearnToPlay").onClick.Invoke();
        Assert.That(table.IsTeaching, Is.True);
        Assert.That(Status(), Is.EqualTo(Lang.Get("tutorial.confirm")));
        table.ConfirmIncomingSeat();

        PlaceTaught(table, "tutorial.place", PlacementKind.Beside);
        UsePowerTaught(table, "tutorial.rotate", OrdinaryCatalog.Rotate, (x, y) => new UseRotate(x, y, 1));
        PlaceTaught(table, "tutorial.rotate.place", PlacementKind.Beside);
        PlaceTaught(table, "tutorial.stack", PlacementKind.OnTop);
        UsePowerTaught(table, "tutorial.bounce", OrdinaryCatalog.Bounce, (x, y) => new UseBounce(x, y));
        PlaceTaught(table, "tutorial.bounce.place", PlacementKind.Beside);
        Assert.That(table.Snapshot.View.Claims.All(claims => claims.Blobbities.Count == 0), Is.True, "nothing claims before the last tile");
        Assert.That(table.Snapshot.View.PendingMatchTile.Id.Value, Is.EqualTo(Tutorial.ClaimTile));
        PlaceTaught(table, "tutorial.claim", PlacementKind.Beside);

        Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), table.Snapshot.Status.Message);
        Assert.That(table.Snapshot.Status.Seat.Value.Value, Is.EqualTo("1"), "you win the tutorial");
        Assert.That(Status(), Is.EqualTo(Lang.Get("tutorial.won")));
        Assert.That(table.Stats.IsEmpty, Is.True, "the lesson never counts");
        Assert.That(DeviceFile.Read(TableSession.StatsFile), Is.Null);
    }

    [Test]
    public void PlayAgain_AfterTheTutorial_IsAnOrdinaryGame()
    {
        var table = NewTable();
        table.BeginTutorial();
        table.ConfirmIncomingSeat();
        Assert.That(LiveButtons("Highlight").Length, Is.EqualTo(1), "the tutorial offers one spot");

        table.PlayAgain();

        Assert.That(table.IsTeaching, Is.False);
        table.ConfirmIncomingSeat();
        Assert.That(LiveButtons("Highlight").Length, Is.EqualTo(table.Snapshot.LegalPlacements.Count), "every legal spot is offered again");
        Assert.That(Status(), Is.Not.EqualTo(Lang.Get("tutorial.place")));
    }

    [Test]
    public void Quit_DuringTheTutorial_ReturnsToSetup_AndEndsTheLesson()
    {
        var table = NewTable();
        table.BeginTutorial();

        LiveButton("Menu").onClick.Invoke();
        LiveButton("MenuQuit").onClick.Invoke();
        LiveButton("ConfirmQuit").onClick.Invoke();

        Assert.That(table.IsTeaching, Is.False);
        Assert.That(LiveButton("Start"), Is.Not.Null);
    }

    // The one offered spot of the taught kind: a wrong spot is refused, the taught one is taken.
    private void PlaceTaught(TableSession table, string hint, PlacementKind kind)
    {
        Assert.That(Status(), Is.EqualTo(Lang.Get(hint)));
        Assert.That(LiveButtons("Highlight").Length, Is.EqualTo(1), hint + ": one spot is offered");
        Assert.That(LiveButtons("Target"), Is.Empty, hint);
        var taught = Tutorial.Narrow(table.Snapshot).LegalPlacements.Single();
        Assert.That(taught.Kind, Is.EqualTo(kind), hint);
        if (kind == PlacementKind.OnTop)
        {
            AssertLessonRing(LiveButtons("Highlight").Single(), hint);
        }
        var other = table.Snapshot.LegalPlacements.First(spot => spot != taught);
        var before = table.Snapshot;
        table.Place(other.TileX, other.TileY);
        Assert.That(table.Snapshot.View.Board.Tiles.Count, Is.EqualTo(before.View.Board.Tiles.Count), hint + ": another spot is refused");
        Assert.That(table.Snapshot.View.PendingMatchTile, Is.EqualTo(before.View.PendingMatchTile));

        table.Place(taught.TileX, taught.TileY);
        Assert.That(table.Snapshot.View.PendingMatchTile, Is.Not.EqualTo(before.View.PendingMatchTile), hint + ": the taught spot is taken");
    }

    private void UsePowerTaught(TableSession table, string hint, SymbolId power, System.Func<int, int, GameAction> action)
    {
        Assert.That(Status(), Is.EqualTo(Lang.Get(hint)));
        Assert.That(LiveButtons("Highlight"), Is.Empty, hint + ": placing waits for the power");
        Assert.That(LiveButtons("Target").Length, Is.EqualTo(1), hint + ": one tile is ringed");
        AssertLessonRing(LiveButtons("Target").Single(), hint);
        var target = Tutorial.Narrow(table.Snapshot).LegalTargets.Single(t => t.Power.Equals(power)).Targets.Single();
        table.Submit(action(target.TileX, target.TileY));
        Assert.That(table.Snapshot.LegalTargets.Where(t => t.Power.Equals(power)).SelectMany(t => t.Targets), Is.Empty, hint + ": the power is used");
    }

    private static void AssertLessonRing(Button tile, string hint)
    {
        var ring = tile.transform.Find("Ring").GetComponent<Image>();
        Assert.That((ring.sprite, ring.color), Is.EqualTo((Ui.LessonRing, SplatPalette.LessonRing)), hint + ": the lesson's ring");
    }

        private string Status() => FindRect("Status").GetComponent<Text>().text;
}
}
