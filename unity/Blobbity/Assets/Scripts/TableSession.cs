namespace Blobbity.Player
{

using System;
using System.Collections.Generic;
using Blobbity.App;
using Blobbity.Rules;
using UnityEngine;

// Forwards the view's input to the App table and draws its snapshot. It starts games, and builds the next game's start from the last
// (same seats, the first seat moved on); it never decides a move. In the guided first game it offers and takes only the lesson's taught move,
// as the App's Tutorial names it. An ordinary game in progress is saved on the device after every input, and offered again at the next launch.
[DefaultExecutionOrder(-100)]
public sealed class TableSession : MonoBehaviour
{
    internal const string SaveFile = "game.txt";
    internal const string StatsFile = "stats.txt";

    private Table _table;
    private TableStart _start;
    private TableView _view;
    private string _summary;
    private GameStats _stats = GameStats.None;

    // True while the guided first game runs: only its taught move is offered or taken, and its hints show.
    private bool _teaching;

    // A new game began, with its first snapshot.
    public event Action<TableSnapshot> GameStarted;

    // A snapshot was drawn after the game moved on.
    public event Action<TableSnapshot> SnapshotRendered;

    // The drawn tile's quarter-turns changed, by the table's own acceptance.
    public event Action QuarterTurnsChanged;

    // The player turned a board tile a quarter with the rotate power, before confirming it.
    public event Action PowerTurned;

    // The setup screen was shown after a game.
    public event Action SetupShown;

    // An item of a recap began to play: the recap's items and the index of the one on screen.
    public event Action<IReadOnlyList<RecapItem>, int> RecapItemStarted;

    // A power splash began on the table, for this power.
    public event Action<SymbolId> SplashStarted;

    // The sound panel asks for a sound at the sound-effect level the player just set.
    public event Action SoundSampleRequested;

    internal IStoreReview StoreReview { get; set; } = new DeviceStoreReview();

    public bool IsStarted => _table != null && _table.IsStarted;

    public TableSnapshot Snapshot => _table.Snapshot;

    private void Awake()
    {
        _view = GetComponent<TableView>();
        if (_view == null)
        {
            _view = gameObject.AddComponent<TableView>();
        }

        var play = _view.PlayView;
        play.PlaceRequested += Place;
        play.Confirmed += ConfirmIncomingSeat;
        play.QuarterTurnsSelected += SetQuarterTurns;
        play.PowerRequested += Submit;
        play.PreviewTurned += () => PowerTurned?.Invoke();
        play.PlayAgainRequested += PlayAgain;
        play.NewSetupRequested += NewSetup;
        play.QuitRequested += NewSetup;
        play.RecapFinished += FinishRecap;
        _view.Recap.RecapItemStarted += (items, index) => RecapItemStarted?.Invoke(items, index);
        _view.Recap.SplashStarted += power => SplashStarted?.Invoke(power);
        _view.Sound.SampleRequested += () => SoundSampleRequested?.Invoke();
        _view.SetupView.Started += Begin;
        _view.SetupView.TutorialRequested += BeginTutorial;
        _stats = GameStats.Read(DeviceFile.Read(StatsFile));
        _view.ShowSetup(TableStart.PassAndPlayDraft(), _stats);
        OfferSavedGame();
    }

    // A save that does not read back to a game, from an older version or a damaged file, is dropped and setup shows as usual.
    private void OfferSavedGame()
    {
        var saved = SavedTable.Read(DeviceFile.Read(SaveFile));
        if (saved is null)
        {
            DeviceFile.Delete(SaveFile);
            return;
        }

        _view.Resume.Resumed += () => Adopt(saved.StartedFrom, saved);
        _view.Resume.NewGameChosen += () =>
        {
            DeviceFile.Delete(SaveFile);
            _view.ShowSetup(saved.StartedFrom, _stats);
        };
        _view.Resume.Show();
    }

    // The shuffle seed is drawn here, at the edge, so the App table stays deterministic.
    public void Begin(TableStart start)
    {
        if (start is null)
        {
            throw new ArgumentNullException(nameof(start));
        }

        Adopt(start, new Table(new LocalSession(), start, start.Shuffle ? new System.Random().Next() : (int?)null));
    }

    public void Begin(TableStart start, GameSetup setup) => Adopt(start, new Table(new LocalSession(), start, setup));

    // The guided first game. Play again after it starts an ordinary game with the same seats.
    public void BeginTutorial() => Adopt(Tutorial.Start, new Table(new LocalSession(), Tutorial.Start, Tutorial.Setup()), teaching: true);

    internal bool IsTeaching => _teaching;

    internal GameStats Stats => _stats;

    // The start the current game began from; New setup pre-fills from it.
    internal TableStart CurrentStart => _start;

    // Same seats, the first seat moved on, the saved computer level, and always shuffled so each game is a fresh deal,
    // even after a game that began unshuffled.
    public void PlayAgain()
    {
        if (_start is null)
        {
            return;
        }

        Begin(new TableStart(_start.SeatCount, _start.AiSeats, (_start.FirstSeatIndex + 1) % _start.SeatCount, shuffle: true, ComputerLevelSettings.Level));
    }

    // Setup comes back filled with the last game's choices, after a finished game or a quit one.
    public void NewSetup()
    {
        if (_start is not null)
        {
            var counted = IsWon && !_teaching;
            DeviceFile.Delete(SaveFile);
            _teaching = false;
            _view.ShowSetup(_start, _stats);
            SetupShown?.Invoke();
            if (counted)
            {
                AskForRating();
            }
        }
    }

    // After a finished game, back on setup, once the player has played enough. The store throttles it further.
    private void AskForRating()
    {
        if (RatingPrompt.Due(_stats.Played, RatingSettings.AskedAt))
        {
            RatingSettings.AskedAt = _stats.Played;
            StoreReview.Request();
        }
    }

    public void Place(int tileX, int tileY) => Commit(() =>
    {
        if (IsTaught(new Place(tileX, tileY, _table.Snapshot.QuarterTurns)))
        {
            _table.Place(tileX, tileY);
        }
    });

    public void Submit(GameAction action) => Commit(() =>
    {
        if (IsTaught(action))
        {
            _table.Submit(action);
        }
    });

    public void ConfirmIncomingSeat() => Commit(() => _table.Confirm());

    public void SetQuarterTurns(int quarterTurns) => Forward(() =>
    {
        var before = _table.Snapshot.QuarterTurns;
        _table.SetQuarterTurns(quarterTurns);
        if (_table.Snapshot.QuarterTurns != before)
        {
            QuarterTurnsChanged?.Invoke();
        }
    });

    // A resumed table arrives started; a new one starts here.
    private void Adopt(TableStart start, Table table, bool teaching = false)
    {
        var fresh = !table.IsStarted;
        if (fresh)
        {
            table.Start();
        }

        _table = table;
        _start = start;
        _summary = null;
        _teaching = teaching;
        if (fresh && !_teaching && IsWon)
        {
            CountWin();
        }

        _view.RenderNewGame(Shown(_table.Snapshot), LessonOf(_table.Snapshot));
        Save();
        GameStarted?.Invoke(_table.Snapshot);
    }

    // The lesson restarts rather than resumes, and a game that is over, or dealt from a given setup, leaves nothing to resume.
    private void Save()
    {
        var text = _teaching ? null : SavedTable.Write(_table);
        if (text is null)
        {
            DeviceFile.Delete(SaveFile);
        }
        else
        {
            DeviceFile.Write(SaveFile, text);
        }
    }

    private bool IsWon => _table.Snapshot.Status.Kind == TableStatusKind.Won;

    // A game counts once, the moment it is won. The lesson, and a game quit or left unfinished, never count.
    private void CountWin()
    {
        _stats = _stats.AfterGame(_start, _table.Snapshot.Status);
        DeviceFile.Write(StatsFile, _stats.Write());
    }

    private bool IsTaught(GameAction action) => !_teaching || Tutorial.Allows(_table.Snapshot, action);

    // What the view draws: in the tutorial, the snapshot with only the taught move offered. Listeners still hear the real one.
    private TableSnapshot Shown(TableSnapshot snapshot) => _teaching ? Tutorial.Narrow(snapshot) : snapshot;

    private TutorialStep? LessonOf(TableSnapshot snapshot) => _teaching ? Tutorial.StepOf(snapshot) : null;

    // A recap or a power splash playing blocks input, since the player reports both as playing.
    private bool IsBlocked => !IsStarted || _view.Recap.IsPlaying;

    // The recap's line stays until the next thing the player does that moves the game on; Spin keeps it.
    private void Commit(Action act)
    {
        if (!IsBlocked)
        {
            _summary = null;
        }

        Forward(act);
    }

    // The view has played what the snapshot carried; this is the one place that acknowledges it, so the table counts it seen.
    private void FinishRecap(IReadOnlyList<RecapItem> shown)
    {
        _summary = RecapSummary.Of(shown);
        Forward(() => _table.AcknowledgeRecap());
    }

    // Input while a recap plays is dropped here too, not only by the view's skip layer, so the table cannot move under the recap.
    private void Forward(Action act)
    {
        if (IsBlocked)
        {
            return;
        }

        var wasWon = IsWon;
        act();
        if (!_teaching && !wasWon && IsWon)
        {
            CountWin();
        }

        Save();
        _view.Render(Shown(_table.Snapshot), _summary, LessonOf(_table.Snapshot));
        SnapshotRendered?.Invoke(_table.Snapshot);
    }
}
}
