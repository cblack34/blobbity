namespace Blobbity.App;

using System.Globalization;
using System.Linq;

// What this device has played: finished games only. A game counts once, when someone wins it; one quit or left unfinished never does.
public sealed record GameStats(int Played, int WonAgainstComputer, int PassAndPlay)
{
    private const string Version = "blobbity-stats 1";

    public static GameStats None { get; } = new(0, 0, 0);

    public bool IsEmpty => Played == 0 && WonAgainstComputer == 0 && PassAndPlay == 0;

    // A human seat won a game with a computer seat; or every seat was human.
    public GameStats AfterGame(TableStart start, TableStatus status)
    {
        if (status.Kind != TableStatusKind.Won || status.Seat is not { } winner)
        {
            return this;
        }

        var anyComputer = start.AiSeats.Any(ai => ai);
        var humanWon = !start.IsAi(start.IndexOf(winner));
        return new GameStats(
            Played + 1,
            WonAgainstComputer + (anyComputer && humanWon ? 1 : 0),
            PassAndPlay + (anyComputer ? 0 : 1));
    }

    public string Write() => string.Join("\n", Version, Played.ToString(CultureInfo.InvariantCulture), WonAgainstComputer.ToString(CultureInfo.InvariantCulture), PassAndPlay.ToString(CultureInfo.InvariantCulture));

    // None for anything that is not a file written by Write.
    public static GameStats Read(string? text)
    {
        var lines = text?.Split('\n');
        if (lines is not { Length: 4 } || lines[0] != Version
            || !int.TryParse(lines[1], NumberStyles.None, CultureInfo.InvariantCulture, out var played)
            || !int.TryParse(lines[2], NumberStyles.None, CultureInfo.InvariantCulture, out var won)
            || !int.TryParse(lines[3], NumberStyles.None, CultureInfo.InvariantCulture, out var passAndPlay))
        {
            return None;
        }

        return passAndPlay > played || won > played - passAndPlay ? None : new GameStats(played, won, passAndPlay);
    }
}
