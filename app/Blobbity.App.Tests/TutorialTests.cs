namespace Blobbity.App.Tests;

using Blobbity.App;
using Blobbity.Rules;

public class TutorialTests
{
    [Test]
    public void TheLesson_TeachesEachStepInTurn_OffersOnlyTheTaughtMove_AndEndsOnTheHumansClaim()
    {
        var table = new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup());
        table.Start();
        Assert.That(Tutorial.StepOf(table.Snapshot), Is.EqualTo(TutorialStep.Confirm));
        table.Confirm();

        PlaceTaught(table, TutorialStep.Place, PlacementKind.Beside);
        UseTaught(table, TutorialStep.Rotate, OrdinaryCatalog.Rotate, at => new UseRotate(at.TileX, at.TileY, 1));
        PlaceTaught(table, TutorialStep.PlaceAfterRotate, PlacementKind.Beside);
        PlaceTaught(table, TutorialStep.Stack, PlacementKind.OnTop);
        UseTaught(table, TutorialStep.Bounce, OrdinaryCatalog.Bounce, at => new UseBounce(at.TileX, at.TileY));
        PlaceTaught(table, TutorialStep.PlaceAfterBounce, PlacementKind.Beside);
        Assert.That(table.Snapshot.View.Claims.All(claims => claims.Blobbities.Count == 0), Is.True, "nothing claims before the last tile");
        PlaceTaught(table, TutorialStep.Claim, PlacementKind.Beside);

        Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), table.Snapshot.Status.Message);
        Assert.That(table.Snapshot.Status.Seat, Is.EqualTo(Tutorial.Start.SeatAt(0)), "the human wins");
        Assert.That(Tutorial.StepOf(table.Snapshot), Is.EqualTo(TutorialStep.Won));
    }

    [Test]
    public void AStoppedTable_HasNoStep_AndOffersEverything()
    {
        var table = new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup());
        table.Start();
        var stopped = new TableSnapshot(table.Snapshot.View, false, false, false, [], [], 0, TableStatus.Stopped(StopReason.OpenRuling, "test"), TableNotice.None);

        Assert.That(Tutorial.StepOf(stopped), Is.Null, "a stop keeps its own line");
        Assert.That(Tutorial.Narrow(stopped), Is.SameAs(stopped));
        Assert.That(Tutorial.Allows(stopped, new Place(0, 1, 0)), Is.True);
    }

    private static void PlaceTaught(Table table, TutorialStep step, PlacementKind kind)
    {
        var snapshot = table.Snapshot;
        Assert.That(Tutorial.StepOf(snapshot), Is.EqualTo(step));
        var narrowed = Tutorial.Narrow(snapshot);
        Assert.That(narrowed.LegalTargets.SelectMany(t => t.Targets), Is.Empty, step + ": placing offers no power target");
        var taught = narrowed.LegalPlacements.Single();
        Assert.That(taught.Kind, Is.EqualTo(kind), step.ToString());
        var other = snapshot.LegalPlacements.First(spot => spot != taught);
        Assert.That(Tutorial.Allows(snapshot, new Place(other.TileX, other.TileY, 0)), Is.False, step + ": another spot is refused");
        Assert.That(Tutorial.Allows(snapshot, new Place(taught.TileX, taught.TileY, 0)), Is.True);

        Assert.That(table.Place(taught.TileX, taught.TileY).IsAccepted, Is.True, step.ToString());
    }

    private static void UseTaught(Table table, TutorialStep step, SymbolId power, Func<BoardPosition, GameAction> use)
    {
        var snapshot = table.Snapshot;
        Assert.That(Tutorial.StepOf(snapshot), Is.EqualTo(step));
        var narrowed = Tutorial.Narrow(snapshot);
        Assert.That(narrowed.LegalPlacements, Is.Empty, step + ": placing waits for the power");
        var target = narrowed.LegalTargets.Single(t => t.Power.Equals(power)).Targets.Single();
        Assert.That(Tutorial.Allows(snapshot, new Place(snapshot.LegalPlacements[0].TileX, snapshot.LegalPlacements[0].TileY, 0)), Is.False, step + ": placing first is refused");

        Assert.That(table.Submit(use(target)).IsAccepted, Is.True, step.ToString());
    }
}
