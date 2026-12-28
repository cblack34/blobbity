namespace Blobbity.App.Tests;

using Blobbity.App;
using Blobbity.Rules;

public class ComputerLevelTests
{
    [Test]
    public void ATableStart_DefaultsToNormal()
    {
        Assert.That(TableStart.HumanThenAi().Level, Is.EqualTo(ComputerLevel.Normal));
        Assert.That(TableStart.PassAndPlayDraft().Level, Is.EqualTo(ComputerLevel.Normal));
    }

    [Test]
    public void Normal_SeatsTheGreedyPlayer_WhoRotatesToClaim()
    {
        Assert.That(ClaimsAfterTheComputersTurn(ComputerLevel.Normal), Is.EqualTo(1));
    }

    [Test]
    public void Easy_SeatsTheSimplePlayer_WhoNeverUsesAPower()
    {
        Assert.That(ClaimsAfterTheComputersTurn(ComputerLevel.Easy), Is.EqualTo(0));
    }

    // Seat 1 sets a red-right-column tile beside the start; seat 2 can claim its red square only by rotating the start.
    private static int ClaimsAfterTheComputersTurn(ComputerLevel level)
    {
        var session = new LocalSession();
        var setup = RepresentativeDeck.Setup(
            ["1", "2"],
            "1",
            [
                Cards.Row("1-a"),
                Cards.Row("1-b"),
                Cards.BlobbityCard("2-square", BlobbityPattern.Square, OrdinaryCatalog.Red),
                Cards.Row("2-b"),
                Cards.Row("replacement"),
                Cards.Row("spare"),
            ],
            [
                new Tile(new TileId("start"), Cards.Blank, Cards.Red, Cards.Blank, Cards.Red),
                Cards.Tile("turnable", Cards.Blank, Cards.Red, Cards.Blank, Cards.Red),
                Cards.Tile("spin", Cell.Symbol(OrdinaryCatalog.Rotate), Cards.Blank, Cards.Blank, Cards.Blank),
                Cards.BlankTile("spare-tile"),
            ]);
        var table = new Table(session, new TableStart(2, [false, true], 0, false, level), setup);
        table.Start();
        table.Confirm();

        var placed = table.Place(1, 0);

        Assert.That(placed.IsAccepted, Is.True, placed.Rejection?.Message);
        return table.Snapshot.View.Claims.Single(claims => claims.Seat.Equals(new SeatId("2"))).Blobbities.Count;
    }
}
