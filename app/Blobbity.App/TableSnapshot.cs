namespace Blobbity.App;

using Blobbity.Rules;

// Everything a GUI draws for the seat holding the device. The lists are empty when nobody may act.
public sealed class TableSnapshot
{
    // The pre-recap signature, kept so existing callers still compile; it carries no recap.
    public TableSnapshot(
        SeatView view,
        bool secretsVisible,
        bool concealVisible,
        bool canAct,
        IReadOnlyList<LegalPlacement> legalPlacements,
        IReadOnlyList<PowerTargets> legalTargets,
        int quarterTurns,
        TableStatus status,
        TableNotice notice)
        : this(view, secretsVisible, concealVisible, canAct, legalPlacements, legalTargets, quarterTurns, status, notice, null, [])
    {
    }

    public TableSnapshot(
        SeatView view,
        bool secretsVisible,
        bool concealVisible,
        bool canAct,
        IReadOnlyList<LegalPlacement> legalPlacements,
        IReadOnlyList<PowerTargets> legalTargets,
        int quarterTurns,
        TableStatus status,
        TableNotice notice,
        SeatId? recapSeat,
        IReadOnlyList<RecapItem> recap)
    {
        View = view ?? throw new ArgumentNullException(nameof(view));
        SecretsVisible = secretsVisible;
        ConcealVisible = concealVisible;
        CanAct = canAct;
        LegalPlacements = Copied.List(legalPlacements, nameof(legalPlacements));
        LegalTargets = CopiedTargets(legalTargets, nameof(legalTargets));
        QuarterTurns = quarterTurns;
        Status = status ?? throw new ArgumentNullException(nameof(status));
        Notice = notice;
        RecapSeat = recapSeat;
        Recap = Copied.Items(recap, nameof(recap));
    }

    public SeatView View { get; }

    public bool SecretsVisible { get; }

    public bool ConcealVisible { get; }

    // True while the seat holding the device may place or use a power; the controls are live only then.
    public bool CanAct { get; }

    // Beside and on-top positions for the chosen orientation.
    public IReadOnlyList<LegalPlacement> LegalPlacements { get; }

    // Every in-play power's targets.
    public IReadOnlyList<PowerTargets> LegalTargets { get; }

    public int QuarterTurns { get; }

    public TableStatus Status { get; }

    // What happened since the last accepted action that the seat could not have seen; None once a human seat's next action is accepted.
    public TableNotice Notice { get; }

    // Whose recap this is: the human holding the device. During a hand-off that is the outgoing holder, not Status.Seat; null until a human holds it.
    public SeatId? RecapSeat { get; }

    // What the human holding the device has not yet seen, oldest first; empty when nothing is pending or nobody holds it. AcknowledgeRecap clears it.
    public IReadOnlyList<RecapItem> Recap { get; }

    private static PowerTargets[] CopiedTargets(IReadOnlyList<PowerTargets>? targets, string paramName)
    {
        var copy = Copied.List(targets, paramName);
        for (var i = 0; i < copy.Length; i++)
        {
            copy[i] = new PowerTargets(copy[i].Power, Copied.List(copy[i].Targets, paramName));
        }

        return copy;
    }
}

public readonly record struct PowerTargets(SymbolId Power, IReadOnlyList<BoardPosition> Targets);
