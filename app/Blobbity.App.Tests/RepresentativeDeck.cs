namespace Blobbity.App.Tests;

using Blobbity.App;
using Blobbity.Rules;

// Every fixture deals a representative deck: ordered for the test, not a census of a physical box.
internal static class RepresentativeDeck
{
    public const string Label = "representative";

    public static GameSetup Setup(string[] seatNames, string firstSeat, BlobbityCard[] blobbities, Tile[] tiles, int claimsRequiredToWin = OrdinaryCatalog.ClaimsRequiredToWin)
    {
        return new GameSetup(
            seatNames.Select(name => new SeatId(name)).ToArray(),
            new SeatId(firstSeat),
            OrdinaryCatalog.Colors,
            OrdinaryCatalog.NonScoringSymbols,
            OrdinaryCatalog.Patterns,
            claimsRequiredToWin,
            blobbities,
            tiles);
    }
}

internal static class Cards
{
    public static readonly Cell Red = Cell.Color(OrdinaryCatalog.Red);

    public static readonly Cell Blue = Cell.Color(OrdinaryCatalog.Blue);

    public static readonly Cell Green = Cell.Color(OrdinaryCatalog.Green);

    public static readonly Cell Purple = Cell.Color(OrdinaryCatalog.Purple);

    public static readonly Cell Blank = Cell.Symbol(OrdinaryCatalog.Blank);

    public static BlobbityCard BlobbityCard(string id, BlobbityPattern pattern, ColorId color) =>
        new(new BlobbityId(id), pattern, color);

    public static BlobbityCard Row(string id) => BlobbityCard(id, BlobbityPattern.Row, OrdinaryCatalog.Purple);

    public static Tile Tile(string id, Cell x0y0, Cell x1y0, Cell x0y1, Cell x1y1) =>
        new(new TileId(id), x0y0, x1y0, x0y1, x1y1);

    public static Tile Solid(string id, Cell cell) => new(new TileId(id), cell, cell, cell, cell);

    public static Tile BlankTile(string id) => Solid(id, Blank);
}

internal static class ClaimingTable
{
    private static readonly string[] Names = ["a", "b", "c", "d"];

    private static readonly Cell[] SeatColors = [Cards.Red, Cards.Blue, Cards.Green, Cards.Purple];

    private static readonly Place[] AroundTheStart =
    [
        new(1, 0, 0),
        new(0, 1, 0),
        new(-1, 0, 0),
        new(0, -1, 0),
    ];

    public static Opened Open(int seatCount)
    {
        var names = Names.Take(seatCount).ToArray();
        var blobbities = new List<BlobbityCard>();
        foreach (var name in names)
        {
            blobbities.Add(Cards.BlobbityCard(name + "-square", BlobbityPattern.Square, ColorOf(name)));
            blobbities.Add(Cards.Row(name + "-row"));
        }

        foreach (var name in names)
        {
            blobbities.Add(Cards.Row(name + "-replacement"));
        }

        blobbities.Add(Cards.Row("spare-blobbity"));

        var tiles = new List<Tile> { Cards.BlankTile("start") };
        for (var i = 0; i < names.Length; i++)
        {
            tiles.Add(Cards.Solid(names[i] + "-tile", SeatColors[i]));
        }

        tiles.Add(Cards.BlankTile("spare-tile"));

        var session = new LocalSession();
        var started = session.Start(RepresentativeDeck.Setup(names, names[0], blobbities.ToArray(), tiles.ToArray()));
        Assert.That(started.IsAccepted, Is.True, RepresentativeDeck.Label + ": " + started.Rejection?.Message);

        var players = new IPlayer[names.Length];
        for (var i = 0; i < names.Length; i++)
        {
            players[i] = new ScriptedPlayer(names[i], AroundTheStart[i]);
        }

        return new Opened(session, players);
    }

    private static ColorId ColorOf(string name) => name switch
    {
        "a" => OrdinaryCatalog.Red,
        "b" => OrdinaryCatalog.Blue,
        "c" => OrdinaryCatalog.Green,
        "d" => OrdinaryCatalog.Purple,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "The representative table has seats a through d."),
    };

    internal sealed record Opened(LocalSession Session, IPlayer[] Players);
}

internal sealed class ScriptedPlayer : IPlayer
{
    private readonly Queue<GameAction> _actions;

    public ScriptedPlayer(string seat, params GameAction[] actions)
    {
        Seat = new SeatId(seat);
        _actions = new Queue<GameAction>(actions);
    }

    public SeatId Seat { get; }

    public GameAction ChooseAction(SeatView view)
    {
        if (!view.Seat.Equals(Seat))
        {
            throw new ArgumentException("The view is for a different seat.", nameof(view));
        }

        if (_actions.Count == 0)
        {
            throw new InvalidOperationException("The script has no action left.");
        }

        return _actions.Dequeue();
    }
}
