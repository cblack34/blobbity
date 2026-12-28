namespace Blobbity.App;

using Blobbity.Rules;

// Looks one move ahead: a claim first, then the move that brings its own blobbities closest to done. It uses a
// rotate or bounce only when that makes a better placement possible, and it cannot see other seats' hands.
public sealed class GreedyAiPlayer : IPlayer
{
    private const int ClaimValue = 1000;

    // A rotate or bounce changes windows only this many tile positions away, so only placements this close can gain from it.
    private const int PowerReach = 2;

    private readonly Func<int, IReadOnlyList<LegalPlacement>> _legalPlacements;
    private readonly Func<SymbolId, IReadOnlyList<BoardPosition>> _legalTargets;
    private readonly Func<GameAction, ActionPreview> _preview;

    public GreedyAiPlayer(
        SeatId seat,
        Func<int, IReadOnlyList<LegalPlacement>> legalPlacements,
        Func<SymbolId, IReadOnlyList<BoardPosition>> legalTargets,
        Func<GameAction, ActionPreview> preview)
    {
        _legalPlacements = legalPlacements ?? throw new ArgumentNullException(nameof(legalPlacements));
        _legalTargets = legalTargets ?? throw new ArgumentNullException(nameof(legalTargets));
        _preview = preview ?? throw new ArgumentNullException(nameof(preview));
        Seat = seat;
    }

    public SeatId Seat { get; }

    public GameAction ChooseAction(SeatView view)
    {
        if (view is null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        if (!view.Seat.Equals(Seat))
        {
            throw new ArgumentException("The view is for a different seat.", nameof(view));
        }

        var tile = view.PendingMatchTile
            ?? throw new InvalidOperationException("No accepted placement was found.");
        var board = new Dictionary<(int X, int Y), Cell>();
        foreach (var cell in view.Board.Cells)
        {
            board[(cell.CellX, cell.CellY)] = cell.Value;
        }

        var own = view.UnclaimedBlobbities;
        var placements = new List<Place>();
        for (var quarterTurns = 0; quarterTurns < 4; quarterTurns++)
        {
            foreach (var legal in _legalPlacements(quarterTurns))
            {
                placements.Add(new Place(legal.TileX, legal.TileY, quarterTurns));
            }
        }

        var (best, bestValue) = BestPlacement(placements, board, tile, own);
        if (best is null)
        {
            throw new InvalidOperationException("No accepted placement was found for tile '" + tile.Id.Value + "'.");
        }

        GameAction chosen = best;
        foreach (var target in _legalTargets(OrdinaryCatalog.Rotate))
        {
            for (var quarterTurns = 1; quarterTurns < 4; quarterTurns++)
            {
                var rotate = new UseRotate(target.TileX, target.TileY, quarterTurns);
                var value = PowerValue(rotate, Rotated(board, target, quarterTurns), placements, target, tile, own);
                if (value > bestValue)
                {
                    chosen = rotate;
                    bestValue = value;
                }
            }
        }

        foreach (var target in _legalTargets(OrdinaryCatalog.Bounce))
        {
            // Buried tiles are hidden, so a bounced position is judged as emptied and open to the placement.
            var candidates = new List<Place>(placements);
            for (var quarterTurns = 0; quarterTurns < 4; quarterTurns++)
            {
                candidates.Add(new Place(target.TileX, target.TileY, quarterTurns));
            }

            var bounce = new UseBounce(target.TileX, target.TileY);
            var value = PowerValue(bounce, Bounced(board, target), candidates, target, tile, own);
            if (value > bestValue)
            {
                chosen = bounce;
                bestValue = value;
            }
        }

        return chosen;
    }

    private (Place? Best, int Value) BestPlacement(List<Place> placements, Dictionary<(int X, int Y), Cell> board, Tile tile, IReadOnlyList<BlobbityCard> own)
    {
        Place? best = null;
        var bestValue = int.MinValue;
        UnresolvedRulingException? ruling = null;
        foreach (var place in placements)
        {
            ActionPreview preview;
            try
            {
                preview = _preview(place);
            }
            catch (UnresolvedRulingException ex)
            {
                ruling ??= ex;
                continue;
            }

            if (!preview.IsAccepted)
            {
                continue;
            }

            var value = (ClaimValue * OwnClaims(preview, own)) + Progress(Placed(board, tile, place, out var written), written, own).Progress;
            if (value > bestValue)
            {
                best = place;
                bestValue = value;
            }
        }

        if (best is null && ruling is not null)
        {
            throw ruling;
        }

        return (best, bestValue);
    }

    // The engine says whether the use is accepted and what it claims; the placement after it can only be judged on
    // this board, because a preview cannot chain. The next call asks the engine again once the use is applied.
    private int PowerValue(
        GameAction use,
        Dictionary<(int X, int Y), Cell> after,
        List<Place> candidates,
        BoardPosition target,
        Tile tile,
        IReadOnlyList<BlobbityCard> own)
    {
        ActionPreview preview;
        try
        {
            preview = _preview(use);
        }
        catch (UnresolvedRulingException)
        {
            // Only this use hits the open ruling; the placement is still playable, so the use is skipped, not the turn.
            return int.MinValue;
        }

        if (!preview.IsAccepted)
        {
            return int.MinValue;
        }

        var remaining = own.Where(blobbity => !preview.ClaimedBlobbityIds.Contains(blobbity.Id)).ToArray();
        var powerClaims = OwnClaims(preview, own);
        var bestFollowUp = 0;
        foreach (var place in candidates)
        {
            // A claiming use is worth playing on its own, so any placement after it counts, not only nearby ones.
            if (powerClaims == 0 && (Math.Abs(place.TileX - target.TileX) > PowerReach || Math.Abs(place.TileY - target.TileY) > PowerReach))
            {
                continue;
            }

            var (claims, progress) = Progress(Placed(after, tile, place, out var written), written, remaining);
            bestFollowUp = Math.Max(bestFollowUp, (ClaimValue * claims) + progress);
        }

        return (ClaimValue * powerClaims) + bestFollowUp;
    }

    // Per blobbity, the best window through a written cell that no other colour blocks: a full one counts as a claim,
    // otherwise the matching cells squared, so three of four beats two pairs.
    private static (int Claims, int Progress) Progress(
        Dictionary<(int X, int Y), Cell> board,
        (int X, int Y)[] written,
        IReadOnlyList<BlobbityCard> blobbities)
    {
        var claims = 0;
        var progress = 0;
        var completed = new HashSet<(BlobbityPattern, ColorId)>();
        foreach (var blobbity in blobbities)
        {
            var best = 0;
            foreach (var shape in PatternShapes.Of(blobbity.Pattern))
            {
                foreach (var cell in written)
                {
                    foreach (var pin in shape)
                    {
                        best = Math.Max(best, Matching(board, shape, cell.X - pin.X, cell.Y - pin.Y, blobbity.Color));
                    }
                }
            }

            // Two identical cards on the same cells claim once, so a repeated card adds no second predicted claim.
            if (best == 4)
            {
                claims += completed.Add((blobbity.Pattern, blobbity.Color)) ? 1 : 0;
            }
            else
            {
                progress += best * best;
            }
        }

        return (claims, progress);
    }

    private static int Matching(Dictionary<(int X, int Y), Cell> board, IReadOnlyList<(int X, int Y)> shape, int originX, int originY, ColorId color)
    {
        var count = 0;
        foreach (var offset in shape)
        {
            if (board.TryGetValue((originX + offset.X, originY + offset.Y), out var cell))
            {
                if (!cell.CountsAs(color))
                {
                    return 0;
                }

                count++;
            }
        }

        return count;
    }

    private static Dictionary<(int X, int Y), Cell> Placed(Dictionary<(int X, int Y), Cell> board, Tile tile, Place place, out (int X, int Y)[] written)
    {
        var after = new Dictionary<(int X, int Y), Cell>(board);
        written = new (int X, int Y)[4];
        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 2; x++)
            {
                var (turnedX, turnedY) = Tile.TurnClockwise(x, y, place.QuarterTurnsClockwise);
                var at = ((place.TileX * 2) + turnedX, (place.TileY * 2) + turnedY);
                after[at] = tile.Local(x, y);
                written[x + (2 * y)] = at;
            }
        }

        return after;
    }

    private static Dictionary<(int X, int Y), Cell> Rotated(Dictionary<(int X, int Y), Cell> board, BoardPosition target, int quarterTurns)
    {
        var after = new Dictionary<(int X, int Y), Cell>(board);
        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 2; x++)
            {
                var (turnedX, turnedY) = Tile.TurnClockwise(x, y, quarterTurns);
                after[((target.TileX * 2) + turnedX, (target.TileY * 2) + turnedY)] = board[((target.TileX * 2) + x, (target.TileY * 2) + y)];
            }
        }

        return after;
    }

    private static Dictionary<(int X, int Y), Cell> Bounced(Dictionary<(int X, int Y), Cell> board, BoardPosition target)
    {
        var after = new Dictionary<(int X, int Y), Cell>(board);
        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 2; x++)
            {
                after.Remove(((target.TileX * 2) + x, (target.TileY * 2) + y));
            }
        }

        return after;
    }

    private static int OwnClaims(ActionPreview preview, IReadOnlyList<BlobbityCard> own) =>
        own.Count(blobbity => preview.ClaimedBlobbityIds.Contains(blobbity.Id));
}
