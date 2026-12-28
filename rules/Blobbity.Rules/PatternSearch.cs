namespace Blobbity.Rules;

internal static class PatternSearch
{
    // Every distinct four-cell set that makes the pattern in the color and holds a written cell.
    public static IReadOnlyCollection<CellSet> CompletingSets(
        BlobbityPattern pattern,
        ColorId color,
        IReadOnlyDictionary<CellCoord, Cell> cells,
        HashSet<CellCoord> written)
    {
        var found = new HashSet<CellSet>();
        foreach (var shape in PatternShapes.Of(pattern))
        {
            foreach (var origin in cells.Keys)
            {
                foreach (var pin in shape)
                {
                    if (TryMatch(origin.X - pin.X, origin.Y - pin.Y, shape, color, cells, written, out var set))
                    {
                        found.Add(set);
                    }
                }
            }
        }

        return found;
    }

    private static bool TryMatch(
        int originX,
        int originY,
        IReadOnlyList<(int X, int Y)> shape,
        ColorId color,
        IReadOnlyDictionary<CellCoord, Cell> cells,
        HashSet<CellCoord> written,
        out CellSet set)
    {
        var coords = new CellCoord[shape.Count];
        var touchesPlacement = false;
        for (var i = 0; i < shape.Count; i++)
        {
            coords[i] = new CellCoord(originX + shape[i].X, originY + shape[i].Y);
            if (!cells.TryGetValue(coords[i], out var cell) || !cell.CountsAs(color))
            {
                set = default;
                return false;
            }

            touchesPlacement |= written.Contains(coords[i]);
        }

        set = CellSet.Of(coords[0], coords[1], coords[2], coords[3]);
        return touchesPlacement;
    }
}
