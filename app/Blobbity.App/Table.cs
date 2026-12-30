namespace Blobbity.App;

using Blobbity.Rules;

// The turn driver: it runs the automated seats, hands the device between seats, and builds what a GUI draws.
// It talks to the match only through the session, so any ISession adapter fits.
public sealed class Table
{
    private const int AutomatedMoveLimit = 64;

    // Keeps the reshuffle's random stream apart from the one TableDeck dealt the same seed with.
    private const int ReshuffleSeedSalt = 0x5EED;

    private readonly ISession _session;
    private readonly TableStart _start;
    private readonly GameSetup _setup;
    private readonly IPlayer?[] _players;
    private readonly RecapFeed _recap;
    private TableSnapshot? _snapshot;
    private int _quarterTurns;
    private bool _conceal;
    private SeatId? _holder;
    private readonly SeatId? _soleHuman;
    private SeatId? _winner;
    private (StopReason Reason, string Message)? _stop;
    private readonly int? _reshuffleSeed;
    private Random? _reshuffleRandom;
    private TableNotice _notice;

    // Every human input that moved an ordinary table on, in order; null for a table dealt from a given setup, which cannot be saved.
    private readonly List<TableInput>? _inputs;

    public Table(ISession session, TableStart start, int? shuffleSeed = null)
        : this(session, start, OrdinarySetup(start, shuffleSeed), start.Shuffle ? shuffleSeed : null)
    {
        _inputs = [];
    }

    public Table(ISession session, TableStart start, GameSetup setup, int? reshuffleSeed = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _start = start ?? throw new ArgumentNullException(nameof(start));
        _setup = setup ?? throw new ArgumentNullException(nameof(setup));
        RequireSameSeats(start, setup);
        _players = BindPlayers(session, start);
        _soleHuman = SoleHumanOf(start, _players);
        _recap = new RecapFeed(setup);
        _reshuffleSeed = reshuffleSeed;
    }

    public bool IsStarted => _snapshot is not null;

    public TableSnapshot Snapshot =>
        _snapshot ?? throw new InvalidOperationException("The table has not started.");

    public TableStart StartedFrom => _start;

    // An ordinary table's seed is its reshuffle seed: both are the shuffled deal's, and an unshuffled table has neither.
    internal int? ShuffleSeed => _reshuffleSeed;

    internal IReadOnlyList<TableInput>? Inputs => _inputs;

    internal bool HasOneHuman => _soleHuman is not null;

    public void Start()
    {
        var started = _session.Start(_setup);
        if (!started.IsAccepted)
        {
            throw new InvalidOperationException(started.Rejection?.Message ?? "The table could not start.");
        }

        _quarterTurns = 0;
        _winner = null;
        _stop = null;
        _holder = _soleHuman;
        _notice = TableNotice.None;
        _inputs?.Clear();
        _recap.Reset();
        _reshuffleRandom = _reshuffleSeed is int seed ? new Random(seed ^ ReshuffleSeedSalt) : null;
        _conceal = _holder is null && IsHuman(_session.CurrentSeat);
        // The match can only await a reshuffle here with one tile, which that method stops on, so nothing is announced.
        ReshuffleWhenTheDeckIsEmpty();
        RunAutomatedSeats();
        Refresh();
    }

    // The current human seat's action. A tap while nobody may act is refused, not an error.
    public SessionResult Submit(GameAction action)
    {
        if (action is null)
        {
            throw new ArgumentNullException(nameof(action));
        }

        if (!CanAct())
        {
            return NotTakingAnAction();
        }

        var result = Apply(_session.CurrentSeat, action);
        if (result.IsAccepted)
        {
            _inputs?.Add(new TableInput(TableInputKind.Action, action));
            RunAutomatedSeats();
        }

        Refresh();
        return result;
    }

    // The current human seat's tile, turned as SetQuarterTurns chose.
    public SessionResult Place(int tileX, int tileY) => Submit(new Place(tileX, tileY, _quarterTurns));

    // The incoming human seat holds the device, so its hand may be drawn. A table never conceals for its only human, so Confirm is then a no-op.
    public void Confirm()
    {
        if (!IsStarted || !_conceal || IsFinished())
        {
            return;
        }

        _conceal = false;
        _holder = _session.CurrentSeat;
        _inputs?.Add(new TableInput(TableInputKind.Confirm, null));
        Refresh();
    }

    // The holder has seen everything logged so far; nothing pending is a no-op. The table never blocks input on a pending recap, the GUI does.
    public void AcknowledgeRecap()
    {
        if (IsStarted && _holder is { } holder && _recap.Acknowledge(holder))
        {
            _inputs?.Add(new TableInput(TableInputKind.Acknowledge, null));
            Refresh();
        }
    }

    public void SetQuarterTurns(int quarterTurns)
    {
        if (quarterTurns is < 0 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(quarterTurns), quarterTurns, "Quarter-turns are 0, 1, 2, or 3.");
        }

        if (!IsStarted || IsFinished())
        {
            return;
        }

        _quarterTurns = quarterTurns;
        Refresh();
    }

    private bool CanAct() => IsStarted && !IsFinished() && !_conceal && IsHuman(_session.CurrentSeat);

    private bool IsFinished() => _stop is not null || _winner is not null;

    private bool IsHuman(SeatId seat) => _players[_start.IndexOf(seat)] is null;

    private void RunAutomatedSeats()
    {
        var moves = 0;
        while (!IsFinished() && _players[_start.IndexOf(_session.CurrentSeat)] is { } player)
        {
            moves++;
            if (moves > AutomatedMoveLimit)
            {
                Stop(StopReason.AiStuck, "AI play did not return to a human seat.");
                return;
            }

            var view = _session.View(player.Seat);
            if (StopWhenNoActionIsPossible(player.Seat, view))
            {
                return;
            }

            GameAction chosen;
            try
            {
                chosen = player.ChooseAction(view);
            }
            catch (Exception ex) when (ex is UnresolvedRulingException or InvalidOperationException)
            {
                Stop(ex is UnresolvedRulingException ? StopReason.OpenRuling : StopReason.AiStuck, ex.Message);
                return;
            }

            var result = Apply(player.Seat, chosen);
            if (!result.IsAccepted)
            {
                if (_stop is null)
                {
                    Stop(StopReason.Refused, result.Rejection?.Message ?? string.Empty);
                }

                return;
            }
        }
    }

    private SessionResult Apply(SeatId seat, GameAction action)
    {
        var before = _session.View(seat).Board;
        SessionResult result;
        try
        {
            result = _session.Submit(seat, action);
        }
        catch (UnresolvedRulingException ex)
        {
            Stop(StopReason.OpenRuling, ex.Message);
            return SessionResult.Reject(new SessionRejection(ex.Message, null));
        }

        if (!result.IsAccepted)
        {
            return result;
        }

        Record(seat, result, before);

        // A placement uses up the turn Spin chose. A rotate carries its own amount, so the drawn tile keeps its placement turn.
        if (action is Place)
        {
            _quarterTurns = 0;
        }

        foreach (var won in result.Events.OfType<GameWon>())
        {
            _winner = won.Seat;
        }

        // A human action is the one thing that retires the notice; an automated seat may move before the human sees it.
        if (IsHuman(seat))
        {
            _holder = seat;
            _notice = TableNotice.None;
        }

        // Only a hand-over to a human other than the last one holding the device hides a hand; AI turns and power uses do not.
        var next = _session.CurrentSeat;
        if (_winner is null && IsHuman(next) && !next.Equals(_holder))
        {
            _conceal = true;
        }

        if (ReshuffleWhenTheDeckIsEmpty())
        {
            _notice = TableNotice.DeckReshuffled;
        }

        return result;
    }

    private void Record(SeatId seat, SessionResult result, BoardView before) =>
        _recap.Record(result.Events, before, _session.View(seat).Board);

    // The match asks for the new draw order from outside; the table supplies it so no seat has to tap for it.
    private bool ReshuffleWhenTheDeckIsEmpty()
    {
        var seat = _session.CurrentSeat;
        var view = _session.View(seat);
        if (!view.AwaitsReshuffle)
        {
            return false;
        }

        // One tile on the board leaves nothing to draw after a reshuffle, so reshuffling would only repeat.
        if (view.TilesToReshuffle.Count < 2)
        {
            Stop(StopReason.OutOfTiles, "The draw deck and the board hold one tile between them, so play cannot continue.");
            return false;
        }

        var result = _session.Submit(seat, new ReshuffleBoard(ReshuffleOrder(view.TilesToReshuffle)));
        if (!result.IsAccepted)
        {
            Stop(StopReason.Refused, result.Rejection?.Message ?? string.Empty);
            return false;
        }

        Record(seat, result, view.Board);
        return true;
    }

    private TileId[] ReshuffleOrder(IReadOnlyList<TileId> tiles)
    {
        var order = new TileId[tiles.Count];
        for (var i = 0; i < order.Length; i++)
        {
            order[i] = tiles[i];
        }

        if (_reshuffleRandom is not null)
        {
            Shuffle.InPlace(order, _reshuffleRandom);
        }

        return order;
    }

    private void Stop(StopReason reason, string message)
    {
        _stop = (reason, message);
        _conceal = false;
    }

    private void Refresh()
    {
        var seat = _session.CurrentSeat;
        var view = _session.View(seat);
        var human = IsHuman(seat);
        var canAct = human && !_conceal && !view.HasEnded && _stop is null;
        if (canAct)
        {
            StopWhenNoActionIsPossible(seat, view);
            canAct = _stop is null;
        }

        _snapshot = new TableSnapshot(
            view,
            secretsVisible: canAct,
            concealVisible: _conceal,
            canAct,
            canAct ? _session.LegalPlacements(seat, _quarterTurns) : [],
            canAct ? TargetsFor(seat, view) : [],
            _quarterTurns,
            StatusFor(seat, view),
            _notice,
            _holder,
            _recap.PendingFor(_holder));
    }

    // A drawn tile with no placement and no power target (two different powers) is an open ruling; a GUI could never reach Submit to surface it.
    private bool StopWhenNoActionIsPossible(SeatId seat, SeatView view)
    {
        if (view.HasEnded || view.AwaitsReshuffle || HasAnyAction(seat, view))
        {
            return false;
        }

        try
        {
            _session.Preview(seat, new Place(0, 0, 0));
        }
        catch (UnresolvedRulingException ex)
        {
            Stop(StopReason.OpenRuling, ex.Message);
            return true;
        }

        Stop(StopReason.OpenRuling, "The drawn tile has no legal placement. That is an open ruling, so the table stopped.");
        return true;
    }

    private bool HasAnyAction(SeatId seat, SeatView view)
    {
        for (var quarterTurns = 0; quarterTurns < 4; quarterTurns++)
        {
            if (_session.LegalPlacements(seat, quarterTurns).Count > 0)
            {
                return true;
            }
        }

        for (var i = 0; i < view.RemainingUses.Count; i++)
        {
            if (_session.LegalTargets(seat, view.RemainingUses[i].Power).Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static SessionResult NotTakingAnAction() =>
        SessionResult.Reject(new SessionRejection("The table is not taking an action.", null));

    private PowerTargets[] TargetsFor(SeatId seat, SeatView view)
    {
        var targets = new PowerTargets[view.RemainingUses.Count];
        for (var i = 0; i < targets.Length; i++)
        {
            var power = view.RemainingUses[i].Power;
            targets[i] = new PowerTargets(power, _session.LegalTargets(seat, power));
        }

        return targets;
    }

    private TableStatus StatusFor(SeatId seat, SeatView view)
    {
        if (_stop is { } stop)
        {
            return TableStatus.Stopped(stop.Reason, stop.Message);
        }

        if (view.HasEnded)
        {
            return _winner is { } winner ? TableStatus.Won(winner) : TableStatus.Ended();
        }

        return _conceal ? TableStatus.ToConfirm(seat) : TableStatus.ToAct(seat);
    }

    private static GameSetup OrdinarySetup(TableStart start, int? shuffleSeed)
    {
        if (start is null)
        {
            throw new ArgumentNullException(nameof(start));
        }

        // The GUI edge draws the seed, so the same start and seed always deal the same table.
        if (start.Shuffle && shuffleSeed is null)
        {
            throw new ArgumentException("A shuffled table needs a seed.", nameof(shuffleSeed));
        }

        int? seed = start.Shuffle ? shuffleSeed : null;
        return TableDeck.Ordinary(start.SeatsInTurnOrder(), start.SeatAt(start.FirstSeatIndex), seed);
    }

    private static void RequireSameSeats(TableStart start, GameSetup setup)
    {
        var seats = start.SeatsInTurnOrder();
        var same = setup.SeatsInTurnOrder.Count == seats.Length && setup.FirstSeat.Equals(start.SeatAt(start.FirstSeatIndex));
        for (var i = 0; same && i < seats.Length; i++)
        {
            same = setup.SeatsInTurnOrder[i].Equals(seats[i]);
        }

        if (!same)
        {
            throw new ArgumentException("The setup's seats and first seat have to match the table start.", nameof(setup));
        }
    }

    // With one human the device never changes hands, so that seat holds it from the start.
    private static SeatId? SoleHumanOf(TableStart start, IPlayer?[] players)
    {
        SeatId? sole = null;
        for (var i = 0; i < start.SeatCount; i++)
        {
            if (players[i] is not null)
            {
                continue;
            }

            if (sole is not null)
            {
                return null;
            }

            sole = start.SeatAt(i);
        }

        return sole;
    }

    private static IPlayer?[] BindPlayers(ISession session, TableStart start)
    {
        var players = new IPlayer?[start.SeatCount];
        for (var i = 0; i < players.Length; i++)
        {
            if (start.IsAi(i))
            {
                var seat = start.SeatAt(i);
                players[i] = start.Level == ComputerLevel.Easy
                    ? new AiPlayer(
                        seat,
                        quarterTurns => session.LegalPlacements(seat, quarterTurns),
                        action => session.Preview(seat, action))
                    : new GreedyAiPlayer(
                        seat,
                        quarterTurns => session.LegalPlacements(seat, quarterTurns),
                        power => session.LegalTargets(seat, power),
                        action => session.Preview(seat, action));
            }
        }

        return players;
    }
}

internal enum TableInputKind
{
    Action,
    Confirm,
    Acknowledge,
}

internal readonly record struct TableInput(TableInputKind Kind, GameAction? Action);
