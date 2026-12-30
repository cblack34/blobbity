namespace Blobbity.App.Tests;

using Blobbity.App;
using Blobbity.Rules;

public class SavedTableTests
{
    // Whole seeded games, saved and read back after every input: the read-back table has to be the same table at every step,
    // and between them the games rotate, bounce, stack, claim, reshuffle and pass the device between seats.
    [Test]
    public void ASavedGame_ReadsBackToTheSameTable_AfterEveryInput()
    {
        var seen = new HashSet<string>();
        foreach (var start in new[]
                 {
                     new TableStart(2, new[] { false, false }, 0, true),
                     new TableStart(3, new[] { false, true, false }, 1, true),
                     new TableStart(4, new[] { true, false, true, false }, 0, true),
                     TableStart.HumanThenAi(),
                     new TableStart(3, new[] { false, true, false }, 1, true, ComputerLevel.Easy),
                 })
        {
            PlayRoundTripping(start, 1, seen);
        }

        Assert.That(seen, Is.SupersetOf(new[] { "rotate", "bounce", "stack", "claim", "reshuffle", "confirm", "acknowledge" }));
    }

    [TestCase(ComputerLevel.Easy)]
    [TestCase(ComputerLevel.Normal)]
    public void ASavedGame_KeepsTheComputersLevel(ComputerLevel level)
    {
        var table = new Table(new LocalSession(), new TableStart(2, new[] { false, true }, 0, true, level), 5);
        table.Start();

        var restored = SavedTable.Read(SavedTable.Write(table));

        Assert.That(restored!.StartedFrom.Level, Is.EqualTo(level));
    }

    [Test]
    public void AReadBackGame_PlaysOnExactlyAsTheOriginal()
    {
        var original = new Table(new LocalSession(), new TableStart(2, new[] { false, true }, 0, true), 42);
        original.Start();
        var random = new Random(7);
        for (var i = 0; i < 10; i++)
        {
            Step(original, random, new HashSet<string>());
        }

        Assert.That(original.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.ToAct).Or.EqualTo(TableStatusKind.ToConfirm), "still in play when saved");
        var restored = SavedTable.Read(SavedTable.Write(original));
        Assert.That(restored, Is.Not.Null);
        var a = new Random(9);
        var b = new Random(9);
        for (var i = 0; i < 40 && original.Snapshot.Status.Kind is TableStatusKind.ToAct or TableStatusKind.ToConfirm; i++)
        {
            Step(original, a, new HashSet<string>());
            Step(restored!, b, new HashSet<string>());
            Assert.That(Describe(restored!), Is.EqualTo(Describe(original)), "step " + i);
        }
    }

    [Test]
    public void AFinishedGame_AndAGameFromAGivenSetup_AreNotSaved()
    {
        var given = new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup());
        given.Start();
        Assert.That(SavedTable.Write(given), Is.Null, "a lesson or a hand-built deal is not saved");

        for (var seed = 1; seed < 20; seed++)
        {
            var table = new Table(new LocalSession(), new TableStart(4, new[] { false, true, true, true }, 0, true), seed);
            table.Start();
            var random = new Random(seed);
            for (var i = 0; i < 400 && table.Snapshot.Status.Kind is TableStatusKind.ToAct or TableStatusKind.ToConfirm; i++)
            {
                Step(table, random, new HashSet<string>());
            }

            if (table.Snapshot.Status.Kind == TableStatusKind.Won)
            {
                Assert.That(SavedTable.Write(table), Is.Null, "a won game is over");
                return;
            }
        }

        Assert.Fail("no seed played to a win");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("not a save")]
    [TestCase("blobbity-save 2\n2 HH 0 5 X\nend 1")]
    [TestCase("blobbity-save 1\n2 HH 0 5\nend 1")]
    [TestCase("blobbity-save 0\n2 HH 0 5\nend 1")]
    [TestCase("blobbity-save 2\n5 HHHHH 0 5 N\nend 1")]
    [TestCase("blobbity-save 2\n2 HH 0 x N\nend 1")]
    [TestCase("blobbity-save 2\n2 HH 0 5 N\nP 99 99 0\nend 1")]
    [TestCase("blobbity-save 2\n2 HH 0 5 N\nQ 1 0\nend 1")]
    [TestCase("blobbity-save 2\n2 HH 0 5 N\nC\nC\nend 1")]
    [TestCase("blobbity-save 2\n2 HH 0 5 N\nS 4\nend 1")]
    public void ADamagedOrForeignSave_ReadsAsNothing(string? text) =>
        Assert.That(SavedTable.Read(text), Is.Null);

    [Test]
    public void ASpinLeftBeforeSaving_IsWhereTheResumedTableStands()
    {
        var table = new Table(new LocalSession(), new TableStart(2, new[] { false, false }, 0, true), 5);
        table.Start();
        table.Confirm();
        table.SetQuarterTurns(2);

        var restored = SavedTable.Read(SavedTable.Write(table));

        Assert.That(restored!.Snapshot.QuarterTurns, Is.EqualTo(2));
        Assert.That(restored.Snapshot.LegalPlacements, Is.EqualTo(table.Snapshot.LegalPlacements));
    }

    [Test]
    public void ASaveOfALoneHumanFromBeforeTheCoverWasSkipped_StillLoadsToTheSameTable()
    {
        var table = new Table(new LocalSession(), TableStart.HumanThenAi(), null);
        table.Start();
        Assert.That(table.Place(table.Snapshot.LegalPlacements[0].TileX, table.Snapshot.LegalPlacements[0].TileY).IsAccepted, Is.True);
        var saved = SavedTable.Write(table)!;
        var lines = saved.Split('\n').ToList();
        lines.Insert(2, "C");

        var restored = SavedTable.Read(string.Join("\n", lines));

        Assert.That(restored, Is.Not.Null);
        Assert.That(Describe(restored!), Is.EqualTo(Describe(table)));
        Assert.That(SavedTable.Write(restored!), Is.EqualTo(saved), "the old Confirm is not recorded again");
    }

    [Test]
    public void ASaveMissingItsLastConfirm_ReadsAsNothing()
    {
        var table = new Table(new LocalSession(), new TableStart(2, new[] { false, false }, 0, true), 5);
        table.Start();
        table.Confirm();
        var saved = SavedTable.Write(table)!;

        Assert.That(SavedTable.Read(saved.Replace("\nC\n", "\n")), Is.Null);
    }

    [Test]
    public void ASaveWhoseDeckChanged_ReadsAsNothing()
    {
        var table = new Table(new LocalSession(), new TableStart(2, new[] { false, false }, 0, true), 5);
        table.Start();
        table.Confirm();
        var saved = SavedTable.Write(table)!;
        Assert.That(SavedTable.Read(saved), Is.Not.Null);

        // The same inputs on another deal stand in for a deck an update changed: they may still be legal, but the board differs.
        Assert.That(SavedTable.Read(saved.Replace("2 HH 0 5", "2 HH 0 6")), Is.Null);
    }

    private static void PlayRoundTripping(TableStart start, int seed, HashSet<string> seen)
    {
        var table = new Table(new LocalSession(), start, start.Shuffle ? seed : null);
        table.Start();
        var random = new Random(seed);
        for (var i = 0; i < 300 && table.Snapshot.Status.Kind is TableStatusKind.ToAct or TableStatusKind.ToConfirm; i++)
        {
            Step(table, random, seen);
            var saved = SavedTable.Write(table);
            if (table.Snapshot.Status.Kind is not (TableStatusKind.ToAct or TableStatusKind.ToConfirm))
            {
                Assert.That(saved, Is.Null, "a finished game leaves nothing to resume");
                return;
            }

            var restored = SavedTable.Read(saved);
            Assert.That(restored, Is.Not.Null, start.SeatCount + " seats, seed " + seed + ", step " + i);
            Assert.That(Describe(restored!), Is.EqualTo(Describe(table)), start.SeatCount + " seats, seed " + seed + ", step " + i);
            Assert.That(restored!.StartedFrom.AiSeats, Is.EqualTo(start.AiSeats));
        }
    }

    // One input, as a player might give it: confirm a hand-over, see a recap, or move, using a power or stacking when it can.
    private static void Step(Table table, Random random, HashSet<string> seen)
    {
        var snapshot = table.Snapshot;
        if (snapshot.ConcealVisible)
        {
            table.Confirm();
            seen.Add("confirm");
            return;
        }

        if (snapshot.Recap.Count > 0 && random.Next(2) == 0)
        {
            table.AcknowledgeRecap();
            seen.Add("acknowledge");
            return;
        }

        var powers = snapshot.LegalTargets.Where(targets => targets.Targets.Count > 0).ToArray();
        SessionResult result;
        if (powers.Length > 0 && random.Next(2) == 0)
        {
            var power = powers[random.Next(powers.Length)];
            var at = power.Targets[random.Next(power.Targets.Count)];
            var rotate = power.Power.Equals(OrdinaryCatalog.Rotate);
            seen.Add(rotate ? "rotate" : "bounce");
            result = table.Submit(rotate ? new UseRotate(at.TileX, at.TileY, 1 + random.Next(3)) : new UseBounce(at.TileX, at.TileY));
        }
        else
        {
            table.SetQuarterTurns(random.Next(4));
            var spots = table.Snapshot.LegalPlacements;
            var onTop = spots.Where(spot => spot.Kind == PlacementKind.OnTop).ToArray();
            var spot = onTop.Length > 0 ? onTop[0] : spots[random.Next(spots.Count)];
            if (onTop.Length > 0)
            {
                seen.Add("stack");
            }

            result = table.Place(spot.TileX, spot.TileY);
        }

        Assert.That(result.IsAccepted, Is.True, result.Rejection?.Message);
        if (result.Events.OfType<BlobbityClaimed>().Any())
        {
            seen.Add("claim");
        }

        if (table.Snapshot.Notice == TableNotice.DeckReshuffled)
        {
            seen.Add("reshuffle");
        }
    }

    // Everything a seat can see, and every seat's hand, so a difference anywhere in the table shows.
    private static string Describe(Table table)
    {
        var snapshot = table.Snapshot;
        var view = snapshot.View;
        return string.Join(
            "|",
            view.CurrentSeat,
            snapshot.Status.Kind,
            snapshot.ConcealVisible,
            snapshot.CanAct,
            snapshot.RecapSeat,
            snapshot.Recap.Count,
            snapshot.Notice,
            view.PendingMatchTile?.Id,
            string.Join(",", view.RemainingUses),
            string.Join(",", view.UnclaimedBlobbities.Select(card => card.Id)),
            string.Join(",", view.Claims.Select(claims => claims.Seat + ":" + string.Join("/", claims.Blobbities.Select(card => card.Id)))),
            string.Join(",", view.Board.Tiles),
            string.Join(",", view.Board.Cells),
            string.Join(",", snapshot.LegalPlacements));
    }
}
