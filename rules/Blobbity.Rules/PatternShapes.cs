namespace Blobbity.Rules;

// The cell offsets of each blobbity pattern, every orientation. Public so the AI judges progress on the same shapes.
public static class PatternShapes
{
    private static readonly IReadOnlyList<IReadOnlyList<(int X, int Y)>> Rows = ReadOnly(
    [
        [(0, 0), (1, 0), (2, 0), (3, 0)],
        [(0, 0), (0, 1), (0, 2), (0, 3)],
        [(0, 0), (1, 1), (2, 2), (3, 3)],
        [(0, 0), (1, -1), (2, -2), (3, -3)],
    ]);

    private static readonly IReadOnlyList<IReadOnlyList<(int X, int Y)>> Squares = ReadOnly(
    [
        [(0, 0), (1, 0), (0, 1), (1, 1)],
    ]);

    // Length-3 arm with a foot on one end. Eight rotations and reflections.
    // A T, a skew, and a square are not here.
    private static readonly IReadOnlyList<IReadOnlyList<(int X, int Y)>> Ls = ReadOnly(
    [
        [(0, 0), (0, 1), (0, 2), (1, 0)],
        [(0, 0), (0, 1), (1, 1), (2, 1)],
        [(0, 2), (1, 0), (1, 1), (1, 2)],
        [(0, 0), (1, 0), (2, 0), (2, 1)],
        [(0, 0), (1, 0), (1, 1), (1, 2)],
        [(0, 0), (0, 1), (1, 0), (2, 0)],
        [(0, 0), (0, 1), (0, 2), (1, 2)],
        [(0, 1), (1, 1), (2, 0), (2, 1)],
    ]);

    public static IReadOnlyList<IReadOnlyList<(int X, int Y)>> Of(BlobbityPattern pattern) => pattern switch
    {
        BlobbityPattern.Row => Rows,
        BlobbityPattern.Square => Squares,
        BlobbityPattern.L => Ls,
        _ => throw new ArgumentOutOfRangeException(nameof(pattern), pattern, "That pattern has no matcher."),
    };

    // Wrapped so a caller cannot cast back to the arrays and change the shapes every game reads.
    private static IReadOnlyList<IReadOnlyList<(int X, int Y)>> ReadOnly((int X, int Y)[][] shapes) =>
        Array.AsReadOnly(shapes.Select(shape => (IReadOnlyList<(int X, int Y)>)Array.AsReadOnly(shape)).ToArray());
}
