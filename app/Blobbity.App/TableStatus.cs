namespace Blobbity.App;

using Blobbity.Rules;

public enum TableStatusKind
{
    ToConfirm,
    ToAct,
    Won,
    Ended,
    Stopped,
}

// Why the table stopped, for the GUI to put in its own words.
public enum StopReason
{
    // The rules met a case they have not settled.
    OpenRuling,

    // The draw deck and the board hold one tile between them, so a reshuffle would only repeat.
    OutOfTiles,

    // An AI player found no move, or never handed the turn back to a human.
    AiStuck,

    // The table's own action was refused.
    Refused,
}

// What the table is waiting for. The GUI composes its own words; a stop carries its reason and, for developers, the message that explains it.
public sealed class TableStatus
{
    private TableStatus(TableStatusKind kind, SeatId? seat, StopReason? reason, string? message)
    {
        Kind = kind;
        Seat = seat;
        Reason = reason;
        Message = message;
    }

    public TableStatusKind Kind { get; }

    public SeatId? Seat { get; }

    public StopReason? Reason { get; }

    public string? Message { get; }

    public static TableStatus ToConfirm(SeatId seat) => new(TableStatusKind.ToConfirm, seat, null, null);

    public static TableStatus ToAct(SeatId seat) => new(TableStatusKind.ToAct, seat, null, null);

    public static TableStatus Won(SeatId seat) => new(TableStatusKind.Won, seat, null, null);

    public static TableStatus Ended() => new(TableStatusKind.Ended, null, null, null);

    public static TableStatus Stopped(StopReason reason, string message)
    {
        if (message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }

        return new TableStatus(TableStatusKind.Stopped, null, reason, message);
    }
}
