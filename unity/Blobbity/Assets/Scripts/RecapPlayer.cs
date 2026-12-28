namespace Blobbity.Player
{

using System;
using System.Collections.Generic;
using Blobbity.App;
using Blobbity.Rules;
using UnityEngine;

// Plays a snapshot's recap, or the power splashes of a drawn tile, one item at a time on the stage and says when it is done. It does not
// acknowledge the recap: its owner does that. The two share this one player so a single tap and a single "is something playing" cover both.
// A tap (RecapStage.Skipped) finishes only the current item and goes on to the next. An item that cannot be drawn is logged and waits out
// its time unseen, so what plays always ends and the table never stays blocked.
internal sealed class RecapPlayer
{
    // How long an item that failed to draw holds the recap.
    private const float FailedItemSeconds = 0.2f;

    private readonly RecapStage _stage;
    private Reel _reel;
    private RecapStep _step;
    private float _elapsedSeconds;
    private bool _itemFailed;

    // barSpotOf says where a power's slot on the power bar is, for its splash to land on.
    public RecapPlayer(RecapStage stage, Func<SymbolId, PowerSpot> barSpotOf)
    {
        _stage = stage;
        BeginSplash = new SplashAnimation(stage, barSpotOf).Begin;
        Begin = new RecapAnimations(stage).Begin;
        stage.Skipped += Skip;
    }

    // Raised with every item that was shown, once the last one ends (an instant recap shows none).
    public event Action<IReadOnlyList<RecapItem>> Finished;

    // Raised once the last splash ends or is skipped (instant play shows none).
    public event Action SplashesFinished;

    // Raised with each item's caption as it starts, so the heading can say what is playing.
    public event Action<string> ItemStarted;

    // Raised with the recap's items and the index of the one that starts; a splash has no item.
    public event Action<IReadOnlyList<RecapItem>, int> RecapItemStarted;

    // Raised with the power of each splash as it starts.
    public event Action<SymbolId> SplashStarted;

    // Raised with the power of each splash as it ends, finished or skipped, and even when it failed to draw: it has landed on the power bar, which must always be released.
    public event Action<SymbolId> SplashLanded;

    // Tests set this so a recap is over the moment it starts and nothing is drawn, as if every item had been skipped before it was seen.
    // Finished then fires inside the render that carried the recap, so the acknowledge re-renders from within it.
    internal bool PlaysInstantly { get; set; }

    // How an item is drawn; tests swap it to make drawing fail.
    internal Func<TableSnapshot, int, RecapStep> Begin { get; set; }

    // How a splash is drawn; tests swap it to make drawing fail.
    internal Func<PowerSpot, RecapStep> BeginSplash { get; set; }

    public bool IsPlaying => _reel != null;

    // The item on screen, from 0.
    public int Index { get; private set; }

    public int Count => _reel?.Count ?? 0;

    // What the heading says of the item on screen; null when nothing plays.
    public string Caption => _reel?.Caption(Index);

    // A recap already playing keeps playing: input is blocked, so a snapshot cannot change under it.
    public void Play(TableSnapshot snapshot)
    {
        if (IsPlaying || snapshot.Recap.Count == 0)
        {
            return;
        }

        if (PlaysInstantly)
        {
            Finished?.Invoke(Array.Empty<RecapItem>());
            return;
        }

        var shown = snapshot.Recap;
        Start(new Reel(shown.Count, index => Begin(snapshot, index), index => RecapSummary.Caption(shown[index]), () => Finished?.Invoke(shown), index => RecapItemStarted?.Invoke(shown, index)));
    }

    // One splash per spot, for the drawn tile's powers. Nothing plays if something already does.
    public void PlaySplashes(IReadOnlyList<PowerSpot> spots)
    {
        if (IsPlaying || spots.Count == 0 || PlaysInstantly)
        {
            return;
        }

        Start(new Reel(spots.Count, index => BeginSplash(spots[index]), index => SplashAnimation.Caption(spots[index].Power), () => SplashesFinished?.Invoke(), index => { if (!_itemFailed) { SplashStarted?.Invoke(spots[index].Power); } }, index => SplashLanded?.Invoke(spots[index].Power)));
    }

    public void Tick(float unscaledSeconds)
    {
        if (!IsPlaying)
        {
            return;
        }

        _elapsedSeconds += unscaledSeconds;
        if (_elapsedSeconds >= _step.Seconds)
        {
            Skip();
            return;
        }

        Draw(_elapsedSeconds / _step.Seconds);
    }

    // Finishes the current item at once and starts the next; after the last, the recap is over.
    public void Skip()
    {
        if (!IsPlaying)
        {
            return;
        }

        Draw(1f);
        _stage.Clear();
        _reel.Ended?.Invoke(Index);
        if (Index + 1 < _reel.Count)
        {
            StartItem(Index + 1);
            return;
        }

        var done = _reel.Done;
        End();
        done();
    }

    // Drops what is playing without saying it finished, for a new game or the setup screen.
    public void Cancel()
    {
        if (IsPlaying)
        {
            End();
        }
    }

    private void End()
    {
        _reel = null;
        _step = null;
        _stage.Close();
    }

    private void Start(Reel reel)
    {
        _stage.Open();
        _reel = reel;
        StartItem(0);
    }

    private void StartItem(int index)
    {
        Index = index;
        _elapsedSeconds = 0f;
        _itemFailed = false;
        try
        {
            _step = _reel.Begin(index);
        }
        catch (Exception exception)
        {
            Failed(exception, FailedItemSeconds);
        }

        Draw(0f);
        ItemStarted?.Invoke(_reel.Caption(index));
        _reel.Started(index);
    }

    private void Draw(float progress)
    {
        try
        {
            _step.Apply(progress);
        }
        catch (Exception exception)
        {
            Failed(exception, _step.Seconds);
        }
    }

    // Whatever the item had drawn is wiped, and it idles out its time.
    private void Failed(Exception exception, float seconds)
    {
        _itemFailed = true;
        Debug.LogException(exception);
        _stage.Clear();
        _step = RecapStep.Idle(seconds);
    }

    // What is playing: how many items, how each is drawn and captioned, and what happens once the last one ends.
    private sealed class Reel
    {
        public Reel(int count, Func<int, RecapStep> begin, Func<int, string> caption, Action done, Action<int> started, Action<int> ended = null)
        {
            Count = count;
            Begin = begin;
            Caption = caption;
            Done = done;
            Started = started;
            Ended = ended;
        }

        public int Count { get; }

        public Func<int, RecapStep> Begin { get; }

        public Func<int, string> Caption { get; }

        public Action Done { get; }

        public Action<int> Started { get; }

        // Null for a reel that has nothing to do when an item ends.
        public Action<int> Ended { get; }
    }
}
}
