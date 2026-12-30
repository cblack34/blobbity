namespace Blobbity.App;

using System.Globalization;
using System.Text;
using Blobbity.Rules;

// A game in progress as text: its start and seed, then every human input that moved it on. The table is deterministic, so replaying the
// inputs on a fresh table rebuilds the deck, hands, board, claims and turn exactly, and every move is checked by the rules again on the way.
public static class SavedTable
{
    private const string Confirm = "C";
    private const string Acknowledge = "A";
    private const string Spin = "S";

    private const string Version = "blobbity-save 2";
    private const string End = "end ";

    // Null when there is nothing to resume: a table dealt from a given setup, or a game that is over or stopped.
    // An action with no line here (a reshuffle, which only the table submits) makes the table unsaveable rather than saved short.
    public static string? Write(Table table)
    {
        if (table is null)
        {
            throw new ArgumentNullException(nameof(table));
        }

        if (table.Inputs is not { } inputs || !table.IsStarted || table.Snapshot.Status.Kind is TableStatusKind.Won or TableStatusKind.Ended or TableStatusKind.Stopped)
        {
            return null;
        }

        var start = table.StartedFrom;
        var text = new StringBuilder();
        text.Append(Version).Append('\n');
        text.Append(Join(start.SeatCount, Flags(start), start.FirstSeatIndex, table.ShuffleSeed is int seed ? Number(seed) : "-", start.Level == ComputerLevel.Easy ? "E" : "N")).Append('\n');
        foreach (var input in inputs)
        {
            if (LineOf(input) is not { } line)
            {
                return null;
            }

            text.Append(line).Append('\n');
        }

        // Spin is not a move, so only where it was left matters.
        text.Append(Join(Spin, table.Snapshot.QuarterTurns)).Append('\n');
        text.Append(End).Append(Fingerprint(table));
        return text.ToString();
    }

    // Null for anything that does not replay to the table it was written from: another format, a damaged file, or a deck that has changed since.
    public static Table? Read(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var lines = text.Split('\n');
        if (lines.Length < 3 || lines[0] != Version || !lines[lines.Length - 1].StartsWith(End, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            if (Start(lines[1]) is not { } table)
            {
                return null;
            }

            for (var i = 2; i < lines.Length - 1; i++)
            {
                if (!Replay(table, lines[i]))
                {
                    return null;
                }
            }

            return lines[lines.Length - 1].Substring(End.Length) == Fingerprint(table) ? table : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static string? LineOf(TableInput input) => input.Kind switch
    {
        TableInputKind.Confirm => Confirm,
        TableInputKind.Acknowledge => Acknowledge,
        _ => input.Action is { } action ? Line(action) : null,
    };

    private static string? Line(GameAction action) => action switch
    {
        Place place => Join("P", place.TileX, place.TileY, place.QuarterTurnsClockwise),
        UseRotate rotate => Join("R", rotate.TileX, rotate.TileY, rotate.QuarterTurnsClockwise),
        UseBounce bounce => Join("B", bounce.TileX, bounce.TileY),
        _ => null,
    };

    private static Table? Start(string header)
    {
        var parts = header.Split(' ');
        if (parts.Length != 5 || parts[4] is not ("E" or "N") || !TryNumber(parts[0], out var seats) || !TryNumber(parts[2], out var first) || parts[1].Length != seats)
        {
            return null;
        }

        var ai = new bool[seats];
        for (var i = 0; i < seats; i++)
        {
            ai[i] = parts[1][i] == 'A';
        }

        var shuffled = parts[3] != "-";
        int? seed = null;
        if (shuffled)
        {
            if (!TryNumber(parts[3], out var value))
            {
                return null;
            }

            seed = value;
        }

        var table = new Table(new LocalSession(), new TableStart(seats, ai, first, shuffled, parts[4] == "E" ? ComputerLevel.Easy : ComputerLevel.Normal), seed);
        table.Start();
        return table;
    }

    private static bool Replay(Table table, string line)
    {
        if (line == Confirm)
        {
            // A save from before a lone human skipped the hand-off holds a Confirm no cover asks for.
            if (!table.Snapshot.ConcealVisible && !table.HasOneHuman)
            {
                return false;
            }

            table.Confirm();
            return true;
        }

        if (line.StartsWith(Spin + " ", StringComparison.Ordinal))
        {
            if (!TryNumber(line.Substring(Spin.Length + 1), out var quarterTurns) || quarterTurns is < 0 or > 3)
            {
                return false;
            }

            table.SetQuarterTurns(quarterTurns);
            return true;
        }

        if (line == Acknowledge)
        {
            table.AcknowledgeRecap();
            return true;
        }

        return Action(line) is { } action && table.Submit(action).IsAccepted;
    }

    private static GameAction? Action(string line)
    {
        var parts = line.Split(' ');
        var numbers = new int[parts.Length - 1];
        for (var i = 0; i < numbers.Length; i++)
        {
            if (!TryNumber(parts[i + 1], out numbers[i]))
            {
                return null;
            }
        }

        return (parts[0], numbers.Length) switch
        {
            ("P", 3) => new Place(numbers[0], numbers[1], numbers[2]),
            ("R", 3) => new UseRotate(numbers[0], numbers[1], numbers[2]),
            ("B", 2) => new UseBounce(numbers[0], numbers[1]),
            _ => null,
        };
    }

    // What a replay has to land on: whose turn it is and at which step, the spin, the recap still to see, the powers left, that seat's hand, the drawn tile, every claim, and every cell on the board.
    // A deck changed by an update deals or draws differently, so it misses.
    private static string Fingerprint(Table table)
    {
        var snapshot = table.Snapshot;
        var view = snapshot.View;
        var text = new StringBuilder(view.CurrentSeat.Value);
        text.Append(' ').Append(Join(snapshot.Status.Kind.ToString(), snapshot.QuarterTurns, snapshot.Recap.Count, string.Join("/", view.RemainingUses.Select(use => use.Power.Value + ":" + Number(use.Remaining)))));
        if (view.PendingMatchTile is { } drawn)
        {
            text.Append(' ').Append(drawn.Id.Value).Append('=').Append(string.Join("/", drawn.Local(0, 0), drawn.Local(1, 0), drawn.Local(0, 1), drawn.Local(1, 1)));
        }

        foreach (var card in view.UnclaimedBlobbities)
        {
            text.Append(' ').Append(card.Id.Value);
        }

        foreach (var claims in view.Claims)
        {
            text.Append(' ').Append(claims.Seat.Value).Append(':').Append(string.Join("/", claims.Blobbities.Select(card => card.Id.Value)));
        }

        foreach (var cell in view.Board.Cells)
        {
            text.Append(' ').Append(Number(cell.CellX)).Append(',').Append(Number(cell.CellY)).Append('=').Append(cell.Value);
        }

        return text.ToString();
    }

    private static string Flags(TableStart start)
    {
        var flags = new char[start.SeatCount];
        for (var i = 0; i < flags.Length; i++)
        {
            flags[i] = start.IsAi(i) ? 'A' : 'H';
        }

        return new string(flags);
    }

    private static string Join(params object[] parts) =>
        string.Join(" ", parts.Select(part => part is int number ? Number(number) : part));

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static bool TryNumber(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}
