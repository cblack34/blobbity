namespace Blobbity.Player
{

using System;
using Blobbity.Rules;

// What a screen reader says for the board's pictures: a tile's cells and a blobbity card.
internal static class SpokenText
{
    // The four cells of a tile as drawn, top left first, after quarterTurns clockwise (as TilePainter places them).
    public static string Cells(Func<int, int, Cell> cellAt, int quarterTurns)
    {
        var slots = new string[4];
        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 2; x++)
            {
                var (slotX, slotY) = Tile.TurnClockwise(x, y, quarterTurns);
                slots[((1 - slotY) * 2) + slotX] = Of(cellAt(x, y));
            }
        }

        return Lang.Get("speak.cells", ("a", slots[0]), ("b", slots[1]), ("c", slots[2]), ("d", slots[3]));
    }

    public static string Card(BlobbityCard card) =>
        Lang.Get("speak.card", ("shape", RecapSummary.Shape(card.Pattern)), ("color", Word("color.", card.Color.Value)));

    private static string Of(Cell cell)
    {
        if (cell.IsWild)
        {
            return Lang.Get("speak.wild");
        }

        if (cell.TryGetColor(out var color))
        {
            return Word("color.", color.Value);
        }

        return cell.TryGetSymbol(out var symbol) && !symbol.Equals(OrdinaryCatalog.Blank) ? Word("power.", symbol.Value) : Lang.Get("speak.blank");
    }

    // A colour or power the language file has no word for is read by its id.
    private static string Word(string prefix, string id) => Lang.Has(prefix + id) ? Lang.Get(prefix + id) : id;
}
}
