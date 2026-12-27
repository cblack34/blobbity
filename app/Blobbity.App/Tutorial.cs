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
    Claim,
    Won,
}

// The guided first game: one human seat first against one AI seat, on a scripted deck, to one claim. It teaches a placement, then rotate,
// stack and bounce, then the claim, and narrows the render model to the move being taught. The match still accepts or rejects every
// action as in any game; the lesson only orders the deck and chooses what to offer.
//
// The deck cannot let the lesson go wrong whatever the AI does: blue is the only colour before the last tile and no blobbity is blue, so
// nothing claims early and the AI never claims; the last tile is all red, so it makes the human's red square wherever it lands and however
// it is turned. Each tile has at most one kind of power, so no open ruling stops play. Tiles alternate human, AI, so the red tile is the
// human's draw; a bounce sends a tile to the bottom of the deck, past the win, so it changes nothing ahead.
public static class Tutorial
{
    public const string PlaceTile = "learn-place";
    public const string RotateTile = "learn-rotate";
    public const string StackTile = "learn-stack";
    public const string BounceTile = "learn-bounce";
    public const string ClaimTile = "learn-claim";

    private static readonly Cell Blue = Cell.Color(OrdinaryCatalog.Blue);
    private static readonly Cell Red = Cell.Color(OrdinaryCatalog.Red);
    private static readonly Cell Blank = Cell.Symbol(OrdinaryCatalog.Blank);

    public static TableStart Start => TableStart.HumanThenAi();

    public static GameSetup Setup()
    {
        var seats = Start.SeatsInTurnOrder();
        var tiles = new[]
        {
            TileOf("learn-start", Blue, Blank, Blank, Blue),
            TileOf(PlaceTile, Blue, Blue, Blank, Blank),
            TileOf("learn-ai-1", Blank, Blue, Blue, Blank),
            TileOf(RotateTile, Cell.Symbol(OrdinaryCatalog.Rotate), Blue, Blank, Blank),
            TileOf("learn-ai-2", Blue, Blank, Blue, Blank),
            TileOf(StackTile, Cell.Symbol(OrdinaryCatalog.Stack), Blank, Blue, Blank),
            TileOf("learn-ai-3", Blank, Blue, Blank, Blue),
            TileOf(BounceTile, Cell.Symbol(OrdinaryCatalog.Bounce), Blank, Blank, Blue),
            TileOf("learn-ai-4", Blue, Blue, Blank, Blank),
            TileOf(ClaimTile, Red, Red, Red, Red),
        };

        // Dealt two each in seat order, the human's first; the fifth is the replacement the claim draws.
        var blobbities = new[]
        {
            Card("learn-you-square", BlobbityPattern.Square, OrdinaryCatalog.Red),
            Card("learn-you-l", BlobbityPattern.L, OrdinaryCatalog.Purple),
            Card("learn-ai-row", BlobbityPattern.Row, OrdinaryCatalog.Green),
            Card("learn-ai-l", BlobbityPattern.L, OrdinaryCatalog.Green),
            Card("learn-spare", BlobbityPattern.Row, OrdinaryCatalog.Purple),
        };

        return new GameSetup(seats, seats[0], OrdinaryCatalog.Colors, OrdinaryCatalog.NonScoringSymbols, OrdinaryCatalog.Patterns, 1, blobbities, tiles);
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

    // Whether action is the taught move. A rotate may turn any number of quarters: nothing on the board can claim before the last tile.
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
            ClaimTile => TutorialStep.Claim,
            _ => TutorialStep.Place,
        };
    }

    // An unused power on the drawn tile is taught first, and placing waits for it; the stack tile is placed on top.
    private static (LegalPlacement? Placement, BoardPosition? Target, SymbolId? Power) Taught(TableSnapshot snapshot)
    {
        if (!snapshot.CanAct || snapshot.View.PendingMatchTile is not { } tile)
        {
            return (null, null, null);
        }

        foreach (var power in new[] { OrdinaryCatalog.Rotate, OrdinaryCatalog.Bounce })
        {
            var targets = snapshot.LegalTargets.Where(t => t.Power.Equals(power)).SelectMany(t => t.Targets);
            if (Nearest(targets, p => (p.TileX, p.TileY)) is { } at)
            {
                return (null, at, power);
            }
        }

        var kind = tile.Id.Value == StackTile ? PlacementKind.OnTop : PlacementKind.Beside;
        return (Nearest(snapshot.LegalPlacements.Where(p => p.Kind == kind), p => (p.TileX, p.TileY)), null, null);
    }

    private static bool IsTarget((LegalPlacement? Placement, BoardPosition? Target, SymbolId? Power) taught, SymbolId power, int tileX, int tileY) =>
        taught.Target is { } at && power.Equals(taught.Power) && at.TileX == tileX && at.TileY == tileY;

    // The candidate closest to the starting tile, so the board stays compact; the first listed wins a tie.
    private static T? Nearest<T>(IEnumerable<T> candidates, Func<T, (int X, int Y)> at)
        where T : struct
    {
        T? best = null;
        var bestDistance = int.MaxValue;
        foreach (var candidate in candidates)
        {
            var (x, y) = at(candidate);
            var distance = Math.Abs(x) + Math.Abs(y);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    private static Tile TileOf(string id, Cell x0y0, Cell x1y0, Cell x0y1, Cell x1y1) => new(new TileId(id), x0y0, x1y0, x0y1, x1y1);

    private static BlobbityCard Card(string id, BlobbityPattern pattern, ColorId color) => new(new BlobbityId(id), pattern, color);
}
