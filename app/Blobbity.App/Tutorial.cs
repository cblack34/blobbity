namespace Blobbity.App;

using Blobbity.Rules;

// A step of the guided first game, for the GUI to put in its own words.
public enum TutorialStep
{
    Confirm,
    Place,
    Rotate,
    PlaceAfterRotate,
    Stack,
    Bounce,
    PlaceAfterBounce,
    Won,
}

// The guided first game: one human seat first against one AI seat, on a scripted deck, to three claims. It teaches a placement, then wins
// one blobbity with each power: a rotate, a stack, and the placement after a bounce. It narrows the render model to the move being taught.
// The match still accepts or rejects every action as in any game; the lesson only orders the deck and chooses what to offer.
//
// The deck holds whatever the lesson leaves open. No tile is green, the AI's colour, so every move of the Normal-level GreedyAiPlayer is
// worth the same and it keeps the first legal placement, X then Y, unturned: leftward along row 0, and it never claims. The human's other
// cells are blue or blank. Each power's claim leans on an all-red or all-purple AI tile beside the taught spot and holds however the player
// turns their tile: the start tile's red column, turned any way, lands on one of the two cells beside the red tile, finishing an L; the
// stacked tile's one power cell leaves one of its two cells beside the purple tile purple, finishing an L; the bounce tile's leaves one of
// its rows red, finishing a row. The red row is the replacement the rotate draws, so only the bounce claims it, and the later replacements
// are green. Each tile has at most one kind of power, so no open ruling stops play; the bounced tile goes under the deck, past the win.
public static class Tutorial
{
    private const string PlaceTile = "learn-place";
    private const string RotateTile = "learn-rotate";
    private const string StackTile = "learn-stack";
    private const string BounceTile = "learn-bounce";

    // The blobbities the rotate, the stack, and the placement after the bounce claim, in that order.
    public const string RedL = "learn-red-l";
    public const string PurpleL = "learn-purple-l";
    public const string RedRow = "learn-red-row";

    private static readonly Cell Blue = Cell.Color(OrdinaryCatalog.Blue);
    private static readonly Cell Red = Cell.Color(OrdinaryCatalog.Red);
    private static readonly Cell Purple = Cell.Color(OrdinaryCatalog.Purple);
    private static readonly Cell Blank = Cell.Symbol(OrdinaryCatalog.Blank);

    // Each human tile's taught spot, and the board tile its power is taught on.
    private static readonly Dictionary<string, (BoardPosition Spot, BoardPosition? Target)> Script = new()
    {
        [PlaceTile] = (new BoardPosition(1, 0), null),
        [RotateTile] = (new BoardPosition(0, 1), new BoardPosition(0, 0)),
        [StackTile] = (new BoardPosition(-1, 0), null),
        [BounceTile] = (new BoardPosition(-2, 0), new BoardPosition(-2, 0)),
    };

    public static TableStart Start => TableStart.HumanThenAi();

    public static GameSetup Setup()
    {
        var seats = Start.SeatsInTurnOrder();
        var tiles = new[]
        {
            TileOf("learn-start", Blue, Red, Blue, Red),
            TileOf(PlaceTile, Blue, Blue, Blank, Blank),
            TileOf("learn-ai-red", Red, Red, Red, Red),
            TileOf(RotateTile, Cell.Symbol(OrdinaryCatalog.Rotate), Blue, Blank, Blank),
            TileOf("learn-ai-purple", Purple, Purple, Purple, Purple),
            TileOf(StackTile, Cell.Symbol(OrdinaryCatalog.Stack), Purple, Purple, Purple),
            TileOf("learn-ai-red-row", Red, Red, Red, Red),
            TileOf(BounceTile, Cell.Symbol(OrdinaryCatalog.Bounce), Red, Red, Red),
        };

        // Dealt two each in seat order, the human's first; the rest are the replacements the three claims draw, in order.
        var blobbities = new[]
        {
            Card(RedL, BlobbityPattern.L, OrdinaryCatalog.Red),
            Card(PurpleL, BlobbityPattern.L, OrdinaryCatalog.Purple),
            Card("learn-ai-row", BlobbityPattern.Row, OrdinaryCatalog.Green),
            Card("learn-ai-l", BlobbityPattern.L, OrdinaryCatalog.Green),
            Card(RedRow, BlobbityPattern.Row, OrdinaryCatalog.Red),
            Card("learn-spare-square", BlobbityPattern.Square, OrdinaryCatalog.Green),
            Card("learn-spare-l", BlobbityPattern.L, OrdinaryCatalog.Green),
        };

        return new GameSetup(seats, seats[0], OrdinaryCatalog.Colors, OrdinaryCatalog.NonScoringSymbols, OrdinaryCatalog.Patterns, 3, blobbities, tiles);
    }

    // The step the lesson is on, read from the table; null when the lesson has nothing to say, such as a stop, so the GUI shows its own line.
    public static TutorialStep? StepOf(TableSnapshot snapshot)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        return snapshot.Status.Kind switch
        {
            TableStatusKind.Won => TutorialStep.Won,
            TableStatusKind.ToConfirm => TutorialStep.Confirm,
            TableStatusKind.ToAct when snapshot.CanAct && snapshot.View.PendingMatchTile is { } tile => StepFor(snapshot, tile.Id.Value),
            _ => null,
        };
    }

    // The render model with only the taught move offered: one placement, or one target of the power being taught. When the taught move is
    // not on offer, everything is, so the human is never left with nothing to tap.
    public static TableSnapshot Narrow(TableSnapshot snapshot)
    {
        var taught = Taught(snapshot);
        if (taught.Placement is null && taught.Target is null)
        {
            return snapshot;
        }

        var placements = taught.Placement is { } spot ? new[] { spot } : Array.Empty<LegalPlacement>();
        var targets = snapshot.LegalTargets
            .Select(t => new PowerTargets(t.Power, taught.Target is { } at && t.Power.Equals(taught.Power) ? new[] { at } : Array.Empty<BoardPosition>()))
            .ToArray();
        return new TableSnapshot(snapshot.View, snapshot.SecretsVisible, snapshot.ConcealVisible, snapshot.CanAct, placements, targets,
            snapshot.QuarterTurns, snapshot.Status, snapshot.Notice, snapshot.RecapSeat, snapshot.Recap);
    }

    // Whether action is the taught move. A rotate may turn any number of quarters: each one claims.
    public static bool Allows(TableSnapshot snapshot, GameAction action)
    {
        var taught = Taught(snapshot);
        if (taught.Placement is null && taught.Target is null)
        {
            return true;
        }

        return action switch
        {
            Place place => taught.Placement is { } spot && spot.TileX == place.TileX && spot.TileY == place.TileY,
            UseRotate rotate => IsTarget(taught, OrdinaryCatalog.Rotate, rotate.TileX, rotate.TileY),
            UseBounce bounce => IsTarget(taught, OrdinaryCatalog.Bounce, bounce.TileX, bounce.TileY),
            _ => false,
        };
    }

    private static TutorialStep StepFor(TableSnapshot snapshot, string tile)
    {
        var taught = Taught(snapshot);
        if (taught.Power is { } power)
        {
            return power.Equals(OrdinaryCatalog.Rotate) ? TutorialStep.Rotate : TutorialStep.Bounce;
        }

        return tile switch
        {
            RotateTile => TutorialStep.PlaceAfterRotate,
            StackTile => TutorialStep.Stack,
            BounceTile => TutorialStep.PlaceAfterBounce,
            _ => TutorialStep.Place,
        };
    }

    // An unused power on the drawn tile is taught first, and placing waits for it; then the tile goes on its spot, on top for the stack.
    private static (LegalPlacement? Placement, BoardPosition? Target, SymbolId? Power) Taught(TableSnapshot snapshot)
    {
        if (!snapshot.CanAct || snapshot.View.PendingMatchTile is not { } tile || !Script.TryGetValue(tile.Id.Value, out var step))
        {
            return (null, null, null);
        }

        foreach (var power in snapshot.LegalTargets)
        {
            if (step.Target is { } at && power.Targets.Contains(at))
            {
                return (null, at, power.Power);
            }
        }

        var spot = snapshot.LegalPlacements.Where(p => p.TileX == step.Spot.TileX && p.TileY == step.Spot.TileY).Select(p => (LegalPlacement?)p).FirstOrDefault();
        return (spot, null, null);
    }

    private static bool IsTarget((LegalPlacement? Placement, BoardPosition? Target, SymbolId? Power) taught, SymbolId power, int tileX, int tileY) =>
        taught.Target is { } at && power.Equals(taught.Power) && at.TileX == tileX && at.TileY == tileY;

    private static Tile TileOf(string id, Cell x0y0, Cell x1y0, Cell x0y1, Cell x1y1) => new(new TileId(id), x0y0, x1y0, x0y1, x1y1);

    private static BlobbityCard Card(string id, BlobbityPattern pattern, ColorId color) => new(new BlobbityId(id), pattern, color);
}
