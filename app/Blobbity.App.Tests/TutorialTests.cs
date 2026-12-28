namespace Blobbity.App.Tests;

using Blobbity.App;
using Blobbity.Rules;

public class TutorialTests
{
    [Test]
    public void TheLesson_WinsEachBlobbityWithAPower_OffersOnlyTheTaughtMove_AndEndsOnTheThirdClaim()
    {
        var table = Walk(rotateTurns: 1, turns: [0, 0, 0, 0]);

        Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), table.Snapshot.Status.Message);
        Assert.That(table.Snapshot.Status.Seat, Is.EqualTo(Tutorial.Start.SeatAt(0)), "the human wins");
        Assert.That(Tutorial.StepOf(table.Snapshot), Is.EqualTo(TutorialStep.Won));
    }

    // The lesson narrows where each move goes, not how the player turns it: every turn of the rotate and of each placed tile still claims
    // exactly what its step teaches, and nothing else.
    [Test]
    public void EveryWayThePlayerTurnsTheTiles_ClaimsTheSameBlobbityAtTheSameStep()
    {
        for (var rotate = 1; rotate < 4; rotate++)
        {
            for (var orientations = 0; orientations < 256; orientations++)
            {
                int[] turns = [orientations & 3, (orientations >> 2) & 3, (orientations >> 4) & 3, (orientations >> 6) & 3];
                var table = Walk(rotate, turns);
                Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), "rotate " + rotate + ", turns " + string.Join(",", turns));
            }
        }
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

    [Test]
    public void AtTheRotateStep_OnlyARotateOfTheTaughtTileIsAllowed()
    {
        var table = TableAtRotateStep();
        var snapshot = table.Snapshot;
        var at = Tutorial.Narrow(snapshot).LegalTargets.Single(t => t.Power.Equals(OrdinaryCatalog.Rotate)).Targets.Single();

        Assert.That(Tutorial.Allows(snapshot, new UseRotate(at.TileX + 5, at.TileY, 1)), Is.False, "another tile is refused");
        Assert.That(Tutorial.Allows(snapshot, new UseBounce(at.TileX, at.TileY)), Is.False, "another power is refused");
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void AtTheRotateStep_AnyNumberOfQuarterTurnsIsAllowed(int quarterTurns)
    {
        var snapshot = TableAtRotateStep().Snapshot;
        var at = Tutorial.Narrow(snapshot).LegalTargets.Single(t => t.Power.Equals(OrdinaryCatalog.Rotate)).Targets.Single();

        Assert.That(Tutorial.Allows(snapshot, new UseRotate(at.TileX, at.TileY, quarterTurns)), Is.True);
    }

    [Test]
    public void AtTheBounceStep_OnlyABounceOfTheTaughtTileIsAllowed()
    {
        var table = TableAtBounceStep();
        var snapshot = table.Snapshot;
        var at = Tutorial.Narrow(snapshot).LegalTargets.Single(t => t.Power.Equals(OrdinaryCatalog.Bounce)).Targets.Single();

        Assert.That(Tutorial.Allows(snapshot, new UseBounce(at.TileX + 5, at.TileY)), Is.False, "another tile is refused");
        Assert.That(Tutorial.Allows(snapshot, new UseRotate(at.TileX, at.TileY, 1)), Is.False, "another power is refused");
    }

    [Test]
    public void AtAStepThatDoesNotTeachAPower_UsingOneIsRefused()
    {
        var table = new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup());
        table.Start();
        table.Confirm();
        var snapshot = table.Snapshot;
        Assert.That(Tutorial.StepOf(snapshot), Is.EqualTo(TutorialStep.Place));

        Assert.That(Tutorial.Allows(snapshot, new UseRotate(0, 0, 1)), Is.False);
        Assert.That(Tutorial.Allows(snapshot, new UseBounce(0, 0)), Is.False);
    }

    [Test]
    public void WhenTheTaughtMoveIsMissingButTheTableCanAct_EveryMoveIsOfferedAgain()
    {
        var table = new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup());
        table.Start();
        table.Confirm();
        var live = table.Snapshot;
        var nothingOffered = new TableSnapshot(live.View, live.SecretsVisible, live.ConcealVisible, true, [], [], live.QuarterTurns, live.Status, live.Notice);

        Assert.That(Tutorial.Narrow(nothingOffered), Is.SameAs(nothingOffered));
        Assert.That(Tutorial.Allows(nothingOffered, new Place(0, 1, 0)), Is.True);
        Assert.That(Tutorial.Allows(nothingOffered, new UseRotate(0, 0, 1)), Is.True);
        Assert.That(Tutorial.Allows(nothingOffered, new UseBounce(0, 0)), Is.True);
    }

    // The whole lesson: turns are the quarter-turns of the four placed tiles, in order.
    private static Table Walk(int rotateTurns, int[] turns)
    {
        var table = TableAtRotateStep(turns[0]);
        UseTaught(table, TutorialStep.Rotate, OrdinaryCatalog.Rotate, at => new UseRotate(at.TileX, at.TileY, rotateTurns), Tutorial.RedL);
        PlaceTaught(table, TutorialStep.PlaceAfterRotate, PlacementKind.Beside, turns[1]);
        PlaceTaught(table, TutorialStep.Stack, PlacementKind.OnTop, turns[2], Tutorial.PurpleL);
        UseTaught(table, TutorialStep.Bounce, OrdinaryCatalog.Bounce, at => new UseBounce(at.TileX, at.TileY));
        PlaceTaught(table, TutorialStep.PlaceAfterBounce, PlacementKind.Beside, turns[3], Tutorial.RedRow);
        return table;
    }

    private static Table TableAtRotateStep(int turns = 0)
    {
        var table = new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup());
        table.Start();
        table.Confirm();
        PlaceTaught(table, TutorialStep.Place, PlacementKind.Beside, turns);
        Assert.That(Tutorial.StepOf(table.Snapshot), Is.EqualTo(TutorialStep.Rotate));
        return table;
    }

    private static Table TableAtBounceStep()
    {
        var table = TableAtRotateStep();
        UseTaught(table, TutorialStep.Rotate, OrdinaryCatalog.Rotate, at => new UseRotate(at.TileX, at.TileY, 1), Tutorial.RedL);
        PlaceTaught(table, TutorialStep.PlaceAfterRotate, PlacementKind.Beside);
        PlaceTaught(table, TutorialStep.Stack, PlacementKind.OnTop, claims: Tutorial.PurpleL);
        Assert.That(Tutorial.StepOf(table.Snapshot), Is.EqualTo(TutorialStep.Bounce));
        return table;
    }

    private static void PlaceTaught(Table table, TutorialStep step, PlacementKind kind, int turns = 0, string? claims = null)
    {
        var snapshot = table.Snapshot;
        Assert.That(Tutorial.StepOf(snapshot), Is.EqualTo(step));
        var narrowed = Tutorial.Narrow(snapshot);
        Assert.That(narrowed.LegalTargets.SelectMany(t => t.Targets), Is.Empty, step + ": placing offers no power target");
        var taught = narrowed.LegalPlacements.Single();
        Assert.That(taught.Kind, Is.EqualTo(kind), step.ToString());
        var other = snapshot.LegalPlacements.First(spot => spot != taught);
        Assert.That(Tutorial.Allows(snapshot, new Place(other.TileX, other.TileY, 0)), Is.False, step + ": another spot is refused");
        Assert.That(Tutorial.Allows(snapshot, new Place(taught.TileX, taught.TileY, turns)), Is.True);

        table.SetQuarterTurns(turns);
        Assert.That(table.Place(taught.TileX, taught.TileY).IsAccepted, Is.True, step.ToString());
        AssertClaimed(table, snapshot, step, claims);
    }

    private static void UseTaught(Table table, TutorialStep step, SymbolId power, Func<BoardPosition, GameAction> use, string? claims = null)
    {
        var snapshot = table.Snapshot;
        Assert.That(Tutorial.StepOf(snapshot), Is.EqualTo(step));
        var narrowed = Tutorial.Narrow(snapshot);
        Assert.That(narrowed.LegalPlacements, Is.Empty, step + ": placing waits for the power");
        var target = narrowed.LegalTargets.Single(t => t.Power.Equals(power)).Targets.Single();
        Assert.That(Tutorial.Allows(snapshot, new Place(snapshot.LegalPlacements[0].TileX, snapshot.LegalPlacements[0].TileY, 0)), Is.False, step + ": placing first is refused");

        Assert.That(table.Submit(use(target)).IsAccepted, Is.True, step.ToString());
        AssertClaimed(table, snapshot, step, claims);
    }

    // The step claims exactly the one blobbity it teaches, or nothing, the player sees it in the recap, and the AI never claims.
    private static void AssertClaimed(Table table, TableSnapshot before, TutorialStep step, string? claims)
    {
        var after = table.Snapshot;
        var human = Tutorial.Start.SeatAt(0);
        var gained = after.View.Claims.Single(c => c.Seat.Equals(human)).Blobbities.Skip(before.View.Claims.Single(c => c.Seat.Equals(human)).Blobbities.Count);
        Assert.That(gained.Select(card => card.Id.Value), Is.EqualTo(claims is null ? Array.Empty<string>() : new[] { claims }), step + " claims");
        Assert.That(after.View.Claims.Where(c => !c.Seat.Equals(human)).SelectMany(c => c.Blobbities), Is.Empty, step + ": the AI never claims");
        if (claims is not null)
        {
            Assert.That(after.Recap.OfType<RecapClaimed>().Select(item => (item.Seat, item.Card.Id.Value)), Does.Contain((human, claims)), step + ": the recap shows it");
        }

        table.AcknowledgeRecap();
    }
}
