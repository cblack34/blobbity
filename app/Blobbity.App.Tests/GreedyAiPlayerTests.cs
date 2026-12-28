namespace Blobbity.App.Tests;

using System.Diagnostics;
using Blobbity.App;
using Blobbity.Rules;

public class GreedyAiPlayerTests
{
    private static readonly Cell Rotate = Cell.Symbol(OrdinaryCatalog.Rotate);

    [Test]
    public void ChooseAction_OnTheClaimingTable_TakesTheClaim()
    {
        var session = ClaimingTable.Open(3).Session;
        var seat = new SeatId("a");

        var chosen = Ai(session, seat).ChooseAction(session.View(seat));

        var placed = session.Submit(seat, chosen);
        Assert.That(placed.IsAccepted, Is.True, placed.Rejection?.Message);
        Assert.That(placed.Events.OfType<BlobbityClaimed>().Select(claim => claim.Id.Value), Is.EqualTo(new[] { "a-square" }));
    }

    [Test]
    public void ChooseAction_WhenARotateClaims_RotatesFirst()
    {
        // b sets a tile with a red right column beside the start's red right column; turning it twice makes a's red square.
        var session = Open(
            new Tile(new TileId("start"), Cards.Blank, Cards.Red, Cards.Blank, Cards.Red),
            Cards.Tile("turnable", Cards.Blank, Cards.Red, Cards.Blank, Cards.Red),
            Cards.Tile("spin", Rotate, Cards.Blank, Cards.Blank, Cards.Blank));
        var seat = new SeatId("a");

        var chosen = Ai(session, seat).ChooseAction(session.View(seat));

        Assert.That(chosen, Is.TypeOf<UseRotate>());
        var used = session.Submit(seat, chosen);
        Assert.That(used.IsAccepted, Is.True, used.Rejection?.Message);
        Assert.That(used.Events.OfType<BlobbityClaimed>().Select(claim => claim.Id.Value), Is.EqualTo(new[] { "a-square" }));
    }

    [Test]
    public void ChooseAction_WhenARotateOpensAClaimingPlacement_RotatesThenClaims()
    {
        // Blue sits against the start's red column, so no placement claims until the start is turned.
        var session = Open(
            new Tile(new TileId("start"), Cards.Blank, Cards.Red, Cards.Blank, Cards.Red),
            Cards.Solid("wall", Cards.Blue),
            Cards.Tile("spin", Rotate, Cards.Red, Cards.Blank, Cards.Red));
        var seat = new SeatId("a");
        for (var quarterTurns = 0; quarterTurns < 4; quarterTurns++)
        {
            foreach (var legal in session.LegalPlacements(seat, quarterTurns))
            {
                Assert.That(session.Preview(seat, new Place(legal.TileX, legal.TileY, quarterTurns)).ClaimedBlobbityIds, Is.Empty);
            }
        }

        var ai = Ai(session, seat);
        var first = ai.ChooseAction(session.View(seat));
        Assert.That(first, Is.TypeOf<UseRotate>());
        Assert.That(session.Submit(seat, first).IsAccepted, Is.True);

        var placed = session.Submit(seat, ai.ChooseAction(session.View(seat)));

        Assert.That(placed.IsAccepted, Is.True, placed.Rejection?.Message);
        Assert.That(placed.Events.OfType<BlobbityClaimed>().Select(claim => claim.Id.Value), Is.EqualTo(new[] { "a-square" }));
    }

    [Test]
    public void ChooseAction_WhenARotateClaims_CountsAClaimingPlacementFarAboveIt()
    {
        var seat = new SeatId("a");
        var turned = Cards.BlobbityCard("turned", BlobbityPattern.Square, OrdinaryCatalog.Red);
        var placed = Cards.BlobbityCard("placed", BlobbityPattern.Square, OrdinaryCatalog.Blue);
        var cells = new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Select(at => new OccupiedCell(at.Item1, at.Item2, Cards.Blank)).ToArray();
        var view = new SeatView(
            seat,
            [turned, placed],
            [],
            new BoardView([new OccupiedTile(new TileId("start"), 0, 0)], cells),
            seat,
            false,
            Cards.Solid("blue", Cards.Blue),
            [],
            false,
            [],
            4,
            []);
        var far = new Place(0, 3, 0);
        var ai = new GreedyAiPlayer(
            seat,
            _ => [new LegalPlacement(far.TileX, far.TileY, PlacementKind.Beside)],
            power => power.Equals(OrdinaryCatalog.Rotate) ? [new BoardPosition(0, 0)] : [],
            action => action switch
            {
                UseRotate => ActionPreview.Accept([turned.Id]),
                Place => ActionPreview.Accept([placed.Id]),
                _ => ActionPreview.Accept([]),
            });

        var chosen = ai.ChooseAction(view);

        Assert.That(chosen, Is.TypeOf<UseRotate>());
    }

    [Test]
    public void OnTheOrdinaryDeck_BeatsTheSimpleAi_InMostSeededGames()
    {
        const int games = 20;
        var wins = 0;
        var watch = Stopwatch.StartNew();
        for (var seed = 0; seed < games; seed++)
        {
            wins += PlayOut(seed, greedyFirst: seed % 2 == 0) ? 1 : 0;
        }

        watch.Stop();
        Assert.That(wins, Is.GreaterThanOrEqualTo(games * 3 / 4), "greedy won " + wins + " of " + games);
        Assert.That(watch.Elapsed.TotalSeconds / games, Is.LessThan(1.0), "seconds per game");
    }

    // True when the greedy seat wins a two-seat game against the simple one.
    private static bool PlayOut(int seed, bool greedyFirst)
    {
        var greedy = new SeatId("greedy");
        var simple = new SeatId("simple");
        var session = new LocalSession();
        var started = session.Start(TableDeck.Ordinary(greedyFirst ? [greedy, simple] : [simple, greedy], greedyFirst ? greedy : simple, seed));
        Assert.That(started.IsAccepted, Is.True, started.Rejection?.Message);
        var players = new Dictionary<SeatId, IPlayer>
        {
            [greedy] = Ai(session, greedy),
            [simple] = new AiPlayer(simple, turns => session.LegalPlacements(simple, turns), action => session.Preview(simple, action)),
        };

        for (var moves = 0; moves < 1000; moves++)
        {
            var seat = session.CurrentSeat;
            var view = session.View(seat);
            if (view.HasEnded)
            {
                return view.Claims.Single(claims => claims.Seat.Equals(greedy)).Blobbities.Count >= view.ClaimsRequiredToWin;
            }

            var action = view.AwaitsReshuffle ? new ReshuffleBoard(view.TilesToReshuffle) : players[seat].ChooseAction(view);
            var result = session.Submit(seat, action);
            Assert.That(result.IsAccepted, Is.True, "seed " + seed + ": " + result.Rejection?.Message);
        }

        Assert.Fail("seed " + seed + " did not finish");
        return false;
    }

    private static GreedyAiPlayer Ai(LocalSession session, SeatId seat) =>
        new(
            seat,
            quarterTurns => session.LegalPlacements(seat, quarterTurns),
            power => session.LegalTargets(seat, power),
            action => session.Preview(seat, action));

    // b goes first and sets the second tile at (1, 0); then a draws the third.
    private static LocalSession Open(Tile start, Tile forB, Tile forA)
    {
        var session = new LocalSession();
        var started = session.Start(RepresentativeDeck.Setup(
            ["a", "b"],
            "b",
            [
                Cards.BlobbityCard("a-square", BlobbityPattern.Square, OrdinaryCatalog.Red),
                Cards.Row("a-row"),
                Cards.Row("b-row"),
                Cards.Row("b-other"),
                Cards.Row("a-replacement"),
                Cards.Row("spare-blobbity"),
            ],
            [start, forB, forA, Cards.BlankTile("spare-tile")]));
        Assert.That(started.IsAccepted, Is.True, started.Rejection?.Message);
        var setDown = session.Submit(new SeatId("b"), new Place(1, 0, 0));
        Assert.That(setDown.IsAccepted, Is.True, setDown.Rejection?.Message);
        Assert.That(setDown.Events.OfType<BlobbityClaimed>(), Is.Empty);
        return session;
    }
}
