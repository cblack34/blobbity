namespace Blobbity.Player.Tests
{

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The sound effects: which sound each moment makes, that each moment makes one, and the levels and the music's give-way around them.
// Recaps play for real, since a sound goes with what the recap shows.
public class SfxPlayModeTests : TableSessionFixture
{
    private static readonly string[] AllSounds = SfxPlayer.Names;
    private static readonly SeatId SeatOne = new SeatId("1");

    private readonly List<string> _played = new List<string>();
    private readonly List<string> _said = new List<string>();

    protected override bool RecapsPlayInstantly => false;

    [SetUp]
    public void ForgetWhatPlayed()
    {
        _played.Clear();
        _said.Clear();
    }

    protected override void TableCreated(GameObject root) => root.AddComponent<SfxPlayer>().Played += name => (name.StartsWith("Voice/") ? _said : _played).Add(name);

    [Test]
    public void EverySoundEffect_LoadsFromResources_AsAShortClipDecompressedOnLoad()
    {
        foreach (var name in AllSounds)
        {
            var clip = Resources.Load<AudioClip>("Sfx/" + name);
            Assert.That(clip, Is.Not.Null, name);
            Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), name);
            Assert.That(clip.length, Is.GreaterThan(0.1f).And.LessThan(3.5f), name);
        }
    }

    [Test]
    public void EveryPowersVoice_LoadsFromResources_AsAShortClipDecompressedOnLoad()
    {
        foreach (var name in SfxPlayer.VoiceNames)
        {
            var clip = Resources.Load<AudioClip>("Voice/en/" + name);
            Assert.That(clip, Is.Not.Null, name);
            Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), name);
            Assert.That(clip.length, Is.GreaterThan(0.3f).And.LessThan(2f), name);
        }
    }

    [Test]
    public void EachKindOfRecapItem_HasItsSound_AndAReshuffleHasNone()
    {
        var cells = new OccupiedCell[0];
        var card = new BlobbityCard(new BlobbityId("m"), BlobbityPattern.Row, OrdinaryCatalog.Purple);
        var tile = new TileId("t");

        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapPlaced(SeatOne, tile, 0, 0, 0, cells, false) }, 0), Is.EqualTo("place"));
        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapPlaced(SeatOne, tile, 0, 0, 0, cells, true) }, 0), Is.EqualTo("stack"));
        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapRotated(SeatOne, 0, 0, 1, cells) }, 0), Is.EqualTo("rotate-power"));
        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapBounced(SeatOne, 0, 0, cells, cells) }, 0), Is.EqualTo("bounce"));
        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapClaimed(SeatOne, card) }, 0), Is.EqualTo("claim"));
        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapWon(SeatOne, 4) }, 0), Is.EqualTo("win"));
        Assert.That(SfxPlayer.NameFor(new RecapItem[] { new RecapReshuffled(SeatOne) }, 0), Is.Null);
    }

    [Test]
    public void ARunOfClaims_SoundsOnceAtItsFirst_AndNotAtAllWhenTheWinEndsIt()
    {
        var card = new BlobbityCard(new BlobbityId("m"), BlobbityPattern.Row, OrdinaryCatalog.Purple);
        var claims = new RecapItem[] { new RecapClaimed(SeatOne, card), new RecapClaimed(SeatOne, card), new RecapClaimed(SeatOne, card) };
        Assert.That(Enumerable.Range(0, 3).Select(i => SfxPlayer.NameFor(claims, i)), Is.EqualTo(new[] { "claim", null, null }));

        var winning = claims.Append(new RecapWon(SeatOne, 4)).ToArray();
        Assert.That(Enumerable.Range(0, 4).Select(i => SfxPlayer.NameFor(winning, i)), Is.EqualTo(new[] { null, null, null, "win" }));

        var twoRuns = new RecapItem[] { claims[0], new RecapReshuffled(SeatOne), claims[1] };
        Assert.That(Enumerable.Range(0, 3).Select(i => SfxPlayer.NameFor(twoRuns, i)), Is.EqualTo(new[] { "claim", null, "claim" }));
    }

    [Test]
    public void ATileBesideOthers_SoundsPlace_AsItsRecapStarts_AndAgainForTheNextPlayerWhoSeesItReplayed()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        Assert.That(_played, Is.Empty, "the power-less draw and the table opening make no sound");
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);

        table.Place(spot.TileX, spot.TileY);

        Assert.That(_played, Is.EqualTo(new[] { "place" }), "the acting player's own move is in their recap, and sounds when it starts");
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "place" }), "finishing the recap adds nothing");

        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "place", "place" }), "the next player is shown the move too, once");
    }

    [Test]
    public void ATileOnTop_SoundsStack_NotPlace()
    {
        var table = BeginHumanTable(StackSetup());
        SkipTheWholeRecap();
        _played.Clear();

        table.Place(0, 0);

        Assert.That(table.Snapshot.Recap.OfType<RecapPlaced>().Single().Covered, Is.True);
        Assert.That(_played, Is.EqualTo(new[] { "stack" }));
    }

    [Test]
    public void TurningTheDrawnTile_SoundsRotate_OnlyWhenTheTurnChanges()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();

        table.SetQuarterTurns(1);
        table.SetQuarterTurns(1);
        table.SetQuarterTurns(2);

        Assert.That(_played, Is.EqualTo(new[] { "rotate", "rotate" }));
    }

    [Test]
    public void TurningASelectedBoardTile_ForTheRotatePower_SoundsRotate_OnEachTap_AndIsSilentWhenMuted()
    {
        var table = BeginHumanTable(RotateSetup());
        SkipTheWholeRecap();
        _played.Clear();
        LiveButton("Target0_0").onClick.Invoke();
        Assert.That(_played, Is.Empty, "selecting the tile is silent");

        LiveButton("Turn").onClick.Invoke();
        LiveButton("Turn").onClick.Invoke();
        Assert.That(_played, Is.EqualTo(new[] { "rotate", "rotate" }));

        _played.Clear();
        SoundSettings.SfxMuted = true;
        LiveButton("Turn").onClick.Invoke();
        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void ATurnWhileARecapPlays_IsRefusedAndSilent()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);
        table.Place(spot.TileX, spot.TileY);
        _played.Clear();

        table.SetQuarterTurns(3);

        Assert.That(_root.GetComponent<TableView>().Recap.IsPlaying, Is.True);
        Assert.That(_played, Is.Empty, "input waits for the recap");
    }

    [Test]
    public void ATurnAfterTheGameIsWon_IsRefusedAndSilent()
    {
        var table = BeginFinishedGame(TableStart.PassAndPlayDraft());
        SkipTheWholeRecap();
        _played.Clear();

        table.SetQuarterTurns(2);

        Assert.That(_played, Is.Empty, "the table takes no spin after a win");
    }

    [Test]
    public void TheRotatePower_SoundsRotatePower_NotRotate_AndThePlacementAfterItSoundsPlace()
    {
        var table = BeginHumanTable(RotateSetup());
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "power-reveal" }), "only the splash has sounded");
        _played.Clear();
        var target = table.Snapshot.LegalTargets.Single(power => power.Power.Equals(OrdinaryCatalog.Rotate)).Targets.Single();

        table.Submit(new UseRotate(target.TileX, target.TileY, 1));

        Assert.That(_played, Is.EqualTo(new[] { "rotate-power" }));
        SkipTheWholeRecap();
        var spot = table.Snapshot.LegalPlacements.First();
        table.Place(spot.TileX, spot.TileY);
        Assert.That(_played, Is.EqualTo(new[] { "rotate-power", "place" }));
    }

    [Test]
    public void TheBouncePower_SoundsBounce()
    {
        var table = BeginHumanTable(BounceBoardSetup());
        SkipTheWholeRecap();
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);
        table.Place(spot.TileX, spot.TileY);
        SkipTheWholeRecap();
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        _played.Clear();
        var target = table.Snapshot.LegalTargets.Single(power => power.Power.Equals(OrdinaryCatalog.Bounce)).Targets.First();

        table.Submit(new UseBounce(target.TileX, target.TileY));

        Assert.That(_played, Is.EqualTo(new[] { "bounce" }));
    }

    [Test]
    public void SeveralClaimsFromOnePlacement_SoundOneClaim()
    {
        var table = BeginHumanTable(PurpleRowSetup());
        SkipTheWholeRecap();

        table.Place(1, 0);

        Assert.That(table.Snapshot.Recap.OfType<RecapClaimed>().Count(), Is.EqualTo(2), "the placement finishes two blobbities");
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "place", "claim" }));
    }

    [Test]
    public void AWinningPlacement_SoundsWinInPlaceOfTheClaim()
    {
        var table = BeginFinishedGame(TableStart.PassAndPlayDraft());

        Assert.That(table.Snapshot.Recap.First(), Is.InstanceOf<RecapPlaced>());
        Assert.That(table.Snapshot.Recap.OfType<RecapClaimed>(), Is.Not.Empty, "there are claims to stay silent about");
        Assert.That(table.Snapshot.Recap.Last(), Is.InstanceOf<RecapWon>());
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "place", "win" }));
    }

    [Test]
    public void AfterAHumanPlacesAgainstAnAi_EveryItemOfTheRecapSoundsOnce_AndNothingSoundsAgainWhenItEnds()
    {
        var table = NewTable();
        table.Begin(TableStart.HumanThenAi());
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        _played.Clear();
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);

        table.Place(spot.TileX, spot.TileY);

        var items = table.Snapshot.Recap;
        Assert.That(items.Count, Is.GreaterThanOrEqualTo(2), "the human's placement, then the AI's turn");
        var recap = _root.GetComponent<TableView>().Recap;
        Assert.That(_played.Count, Is.EqualTo(1), "the first item has started");
        while (recap.IsPlaying)
        {
            LiveButton("RecapSkip").onClick.Invoke();
        }

        var expected = Enumerable.Range(0, items.Count).Select(i => SfxPlayer.NameFor(items, i)).Where(name => name != null).ToArray();
        Assert.That(_played, Is.EqualTo(expected), "one sound for each item that has one, in order");
        Assert.That(_played[0], Is.EqualTo("place"));
        var count = _played.Count;

        table.SetQuarterTurns(0);
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();

        Assert.That(_played.Count, Is.EqualTo(count), "a render does not replay what was shown");
    }

    [Test]
    public void TheTutorial_SoundsEachTaughtMove_AndARefusedMoveIsSilent()
    {
        var table = NewTable();
        table.BeginTutorial();
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        var taught = Tutorial.Narrow(table.Snapshot).LegalPlacements.Single();
        var other = table.Snapshot.LegalPlacements.First(spot => spot != taught);

        table.Place(other.TileX, other.TileY);

        Assert.That(_played, Is.Empty, "a move the lesson does not teach is refused, and silent");

        table.Place(taught.TileX, taught.TileY);

        var items = table.Snapshot.Recap;
        SkipTheWholeRecap();
        Assert.That(items.Count, Is.EqualTo(2), "your tile, then the opponent's");
        Assert.That(_played, Is.EqualTo(items.Select((item, i) => SfxPlayer.NameFor(items, i)).Append("power-reveal")), "one sound for each, once, then the next tile's splash");
        Assert.That(_played[0], Is.EqualTo("place"));
        _played.Clear();

        var rotate = Tutorial.Narrow(table.Snapshot).LegalTargets.Single(power => power.Power.Equals(OrdinaryCatalog.Rotate)).Targets.Single();
        table.Submit(new UseRotate(rotate.TileX, rotate.TileY, 1));
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "rotate-power", "claim" }), "the rotate, then the blobbity it wins");
    }

    [Test]
    public void APowerTilesSplash_SoundsTheReveal_AsItStarts_AndOnlyOnce()
    {
        BeginHumanTable(StackSetup());

        Assert.That(_root.GetComponent<TableView>().Recap.IsPlaying, Is.True, "the splash is showing");
        Assert.That(_played, Is.EqualTo(new[] { "power-reveal" }));
        SkipTheWholeRecap();
        Assert.That(_played, Is.EqualTo(new[] { "power-reveal" }), "ending the splash adds nothing");
    }

    [Test]
    public void TwoSplashes_SoundTwoReveals_EachAsItStarts()
    {
        BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();

        PlaySplashes(OrdinaryCatalog.Rotate, OrdinaryCatalog.Bounce);

        Assert.That(_played, Is.EqualTo(new[] { "power-reveal" }), "the second waits for its splash");
        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(_played, Is.EqualTo(new[] { "power-reveal", "power-reveal" }));
        LiveButton("RecapSkip").onClick.Invoke();
        Assert.That(_played, Is.EqualTo(new[] { "power-reveal", "power-reveal" }), "nothing is left behind when the last ends");
    }

    [Test]
    public void ASplashSaysItsPowersName_OnlyTheFirstTimeThePowerShowsInAGame()
    {
        BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();

        PlaySplashes(OrdinaryCatalog.Rotate, OrdinaryCatalog.Stack, OrdinaryCatalog.Rotate, OrdinaryCatalog.Bounce);
        SkipTheWholeRecap();

        Assert.That(_said, Is.EqualTo(new[] { "Voice/en/rotate", "Voice/en/stack", "Voice/en/bounce" }), "each power once, in the order they showed");
        Assert.That(_played, Is.EqualTo(new[] { "power-reveal", "power-reveal", "power-reveal", "power-reveal" }), "every splash still sounds its reveal");

        PlaySplashes(OrdinaryCatalog.Stack, OrdinaryCatalog.Bounce);
        SkipTheWholeRecap();

        Assert.That(_said.Count, Is.EqualTo(3), "later in the same game they are not named again");
    }

    [Test]
    public void TheTutorialSaysAPowersName_EveryTimeItsSplashShows()
    {
        var table = NewTable();
        table.BeginTutorial();
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        _said.Clear();

        PlaySplashes(OrdinaryCatalog.Rotate, OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();

        Assert.That(table.IsTeaching, Is.True);
        Assert.That(_said, Is.EqualTo(new[] { "Voice/en/rotate", "Voice/en/rotate", "Voice/en/rotate" }));
    }

    [Test]
    public void ANewGame_NamesEveryPowerAgain_WhetherStartedFreshOrPlayedAgainOrAsTheTutorial()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();
        Assert.That(_said.Count, Is.EqualTo(1));
        _said.Clear();

        table.PlayAgain();
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();
        Assert.That(_said, Does.Contain("Voice/en/rotate"), "play again is shuffled, so its own splashes may name powers too");
        _said.Clear();

        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();
        Assert.That(_said, Is.EqualTo(new[] { "Voice/en/rotate" }), "a new setup");

        table.BeginTutorial();
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        _said.Clear();
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();
        Assert.That(_said, Is.EqualTo(new[] { "Voice/en/rotate" }), "learn to play");
    }

    [Test]
    public void TheVoice_IsSilentWhenSoundsAreMuted_AndAPowerNotYetHeardIsStillNamedOnceTheyAreOn()
    {
        BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        SoundSettings.SfxMuted = true;

        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();

        Assert.That(_said, Is.Empty);
        Assert.That(_played, Is.Empty);

        SoundSettings.SfxMuted = false;
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();

        Assert.That(_said, Is.EqualTo(new[] { "Voice/en/rotate" }), "it was never heard, so it is the first time");
    }

    [Test]
    public void TheVoice_IsSilentWhenTheOverallVolumeIsZero_AndAPowerNotYetHeardIsStillNamedOnceItIsBack()
    {
        BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        SoundSettings.OverallVolume = 0f;

        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();

        Assert.That(_said, Is.Empty);

        SoundSettings.OverallVolume = 1f;
        PlaySplashes(OrdinaryCatalog.Rotate);
        SkipTheWholeRecap();

        Assert.That(_said, Is.EqualTo(new[] { "Voice/en/rotate" }), "it was never heard, so it is the first time");
    }

    [Test]
    public void TheVoice_FollowsTheSoundsVolume_AndSoundsAfterTheRevealAtOnce()
    {
        BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        SoundSettings.SfxVolume = 0.4f;

        PlaySplashes(OrdinaryCatalog.Stack);

        Assert.That(Voice("stack").volume, Is.EqualTo(0.4f).Within(0.001f));
        Assert.That(Voice("power-reveal").isPlaying, Is.True, "the reveal is still sounding, the voice overlapping it");
        Assert.That(Voice("stack").isPlaying, Is.True);
    }

    [Test]
    public void ASplashWithSoundsMuted_IsSilent_AndDoesNotDuckTheMusic()
    {
        var music = MusicAtRest();
        var steady = music.Sources[0].volume;
        SoundSettings.SfxMuted = true;

        PlaySplashes(OrdinaryCatalog.Rotate);
        music.Step(0.1f);

        Assert.That(_root.GetComponent<TableView>().Recap.IsPlaying, Is.True, "the splash is showing");
        Assert.That(_played, Is.Empty);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady).Within(0.001f));
    }

    [Test]
    public void ASplash_DucksTheMusicLikeAnyOtherEffect()
    {
        var music = MusicAtRest();
        var steady = music.Sources[0].volume;

        PlaySplashes(OrdinaryCatalog.Rotate);
        music.Step(0.1f);

        Assert.That(music.Sources[0].volume, Is.EqualTo(steady * 0.7f).Within(steady * 0.01f));
    }

    [Test]
    public void ASplashThatCannotBeDrawn_IsSilent()
    {
        var table = NewTable();
        _root.GetComponent<TableView>().Recap.BeginSplash = _ => throw new System.InvalidOperationException("cannot draw this");
        LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("cannot draw this"));
        table.Begin(TableStart.PassAndPlayDraft(), StackSetup());

        table.ConfirmIncomingSeat();

        Assert.That(_root.GetComponent<TableView>().Recap.IsPlaying, Is.True, "held briefly, unseen");
        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void NoSoundForTheSetupScreen()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        table.NewSetup();

        Assert.That(_played, Is.Empty);
    }

    [Test]
    public void TheLevelsDefaultToTheOverallLoudestAndMusicHalf_AndAreSavedAcrossLaunches()
    {
        Assert.That(SoundSettings.OverallVolume, Is.EqualTo(1f));
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.5f));
        Assert.That(SoundSettings.SfxVolume, Is.EqualTo(1f));
        Assert.That((SoundSettings.MusicMuted, SoundSettings.SfxMuted), Is.EqualTo((false, false)));

        SoundSettings.OverallVolume = 0.8f;
        SoundSettings.MusicVolume = 0.3f;
        SoundSettings.MusicMuted = true;
        SoundSettings.SfxVolume = 0.6f;
        SoundSettings.SfxMuted = true;
        AudioListener.volume = 1f;
        SoundSettings.Reload();

        Assert.That(SoundSettings.OverallVolume, Is.EqualTo(0.8f));
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.3f));
        Assert.That(SoundSettings.MusicMuted, Is.True);
        Assert.That(SoundSettings.SfxVolume, Is.EqualTo(0.6f));
        Assert.That(SoundSettings.SfxMuted, Is.True);
        Assert.That(AudioListener.volume, Is.EqualTo(0.8f), "the overall volume is in force from launch");
    }

    [Test]
    public void TheOverallVolume_ScalesTheMusicAndTheSoundEffects_ThroughTheListener_WhichNeitherAppliesAgain()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        table.ConfirmIncomingSeat();
        SoundSettings.SfxVolume = 0.6f;

        SoundSettings.OverallVolume = 0.4f;
        music.Step(5f);
        table.SetQuarterTurns(1);

        Assert.That(AudioListener.volume, Is.EqualTo(0.4f), "the one global volume");
        Assert.That(music.Sources[0].volume, Is.EqualTo(SoundSettings.MusicVolume).Within(0.001f), "the music's own level, not scaled twice");
        Assert.That(Voice("rotate").volume, Is.EqualTo(0.6f).Within(0.001f), "the sound effect's own level, not scaled twice");
    }

    [Test]
    public void TheSoundEffectVolume_ScalesThem_AndItsMuteSilencesThemWithoutDuckingTheMusic()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        music.Step(5f);
        SoundSettings.SfxVolume = 0.25f;

        table.SetQuarterTurns(1);
        Assert.That(Voice("rotate").volume, Is.EqualTo(0.25f).Within(0.001f));

        _played.Clear();
        SoundSettings.SfxMuted = true;
        music.Step(1f);
        var before = music.Sources[0].volume;
        table.SetQuarterTurns(2);
        music.Step(0.05f);

        Assert.That(_played, Is.Empty);
        Assert.That(music.Sources[0].volume, Is.EqualTo(before).Within(0.001f), "a muted sound does not duck the music");
    }

    [Test]
    public void WhileASoundEffectPlays_TheMusicDucksQuicklyToAboutSeventyPercent_AndComesBackSlowerAfterIt()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        music.Step(5f);
        var steady = music.Sources[0].volume;
        var length = Resources.Load<AudioClip>("Sfx/rotate").length;

        table.SetQuarterTurns(1);
        music.Step(0.025f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady * 0.85f).Within(steady * 0.01f), "halfway down after 25 ms");
        music.Step(0.025f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady * 0.7f).Within(steady * 0.01f), "down to 70% after 50 ms");
        music.Step(length - 0.1f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady * 0.7f).Within(steady * 0.01f), "held for as long as the clip");
        music.Step(0.15f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady * 0.85f).Within(steady * 0.01f), "halfway back 150 ms after it ends");
        music.Step(0.3f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady).Within(steady * 0.001f));
    }

    [Test]
    public void OurOwnSoundEffects_CountAsOurAudio_SoTheAndroidOtherAudioCheckIsNotAskedAtTheGameStartOrWhileTheyPlay()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        var asked = new List<bool>();
        music.OtherAudioPlaying = ourAudioSounding =>
        {
            asked.Add(ourAudioSounding);
            return ourAudioSounding ? (bool?)null : false;
        };
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        music.Step(1.1f);
        Assert.That(asked, Is.EqualTo(new[] { false, false }), "silent, the game start and the poll ask");

        table.SetQuarterTurns(1);
        music.Step(1.1f, AudioSettings.dspTime);
        Assert.That(asked.Last(), Is.True, "the poll finds a sound effect sounding, where isMusicActive could not tell it from other audio");

        table.SetQuarterTurns(2);
        table.PlayAgain();
        Assert.That(asked.Last(), Is.True, "so does a new game's start, as a win's jingle may still sound");
    }

    [Test]
    public void ANewGameStartedWhileOurAudioSounds_KeepsTheLastOtherAudioAnswer_SoTheMusicStaysMutedUnderAnotherApp()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = ourAudioSounding => ourAudioSounding ? (bool?)null : true;
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        Assert.That(music.OtherAudioMuting, Is.True, "silent, the game start hears the other app");

        table.SetQuarterTurns(1);
        table.PlayAgain();
        Assert.That(music.OtherAudioMuting, Is.True, "a sound effect is still sounding, so the check cannot tell; the last answer stands");
    }

    [Test]
    public void ASoundEffect_CountsAsOurAudioUntilItsEndOnTheAudioClock_EvenWhenTheFrameCountdownRunsOutFirst()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        var asked = new List<bool>();
        music.OtherAudioPlaying = ourAudioSounding =>
        {
            asked.Add(ourAudioSounding);
            return ourAudioSounding ? (bool?)null : false;
        };
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        _root.GetComponent<SfxPlayer>().Play("win");
        music.Step(2.5f, AudioSettings.dspTime);
        music.Step(1.1f, AudioSettings.dspTime);
        Assert.That(asked.Last(), Is.True, "frame time ran past the win, but the audio clock says it still sounds");
    }

    [Test]
    public void MutingSoundEffectsMidSound_ReleasesTheMusicFromTheDuck()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        music.Step(5f);
        var steady = music.Sources[0].volume;
        _root.GetComponent<SfxPlayer>().Play("win");
        music.Step(0.1f);
        Assert.That(music.Sources[0].volume, Is.LessThan(steady), "ducked under the win");

        SoundSettings.SfxMuted = true;
        music.Step(0.4f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(steady).Within(steady * 0.001f), "nothing heard, so nothing to duck under");
    }

    [UnityTest]
    public IEnumerator ASoundStillPlaying_IsNotCutOff_WhenTheSourcesComeRoundAgain()
    {
        NewTable();
        var sfx = _root.GetComponent<SfxPlayer>();
        sfx.Play("win");
        sfx.Play("rotate");
        sfx.Play("rotate");
        sfx.Play("rotate");
        yield return new WaitForSeconds(0.6f);
        Assert.That(Voice("win").isPlaying, Is.True, "the win outlasts the turns");

        sfx.Play("place");
        Assert.That(Voice("win").isPlaying, Is.True, "a free source takes the new sound, not the one still sounding the win");
    }

    [Test]
    public void ChangingTheSoundEffectLevel_ReachesASoundAlreadyPlaying()
    {
        NewTable();
        var sfx = _root.GetComponent<SfxPlayer>();
        sfx.Play("win");
        SoundSettings.SfxVolume = 0.3f;
        sfx.SendMessage("Update");
        Assert.That(Voice("win").volume, Is.EqualTo(0.3f).Within(0.001f));

        SoundSettings.SfxMuted = true;
        sfx.SendMessage("Update");
        Assert.That(Voice("win").volume, Is.EqualTo(0f));
    }

    private AudioSource Voice(string clip) => _root.GetComponents<AudioSource>().Single(source => source.clip != null && source.clip.name == clip);

    // Two humans: the first seat's second tile finishes a purple row beside the start, which claims both of its purple-row blobbities.
    private static GameSetup PurpleRowSetup()
    {
        var purple = Cell.Color(OrdinaryCatalog.Purple);
        return SetupFrom(
            new[] { "a1", "a2", "b1", "b2", "r1", "r2", "r3", "r4" },
            new Tile(new TileId("start"), purple, purple, purple, purple),
            new Tile(new TileId("next"), purple, purple, purple, purple),
            BlankTile("pad"));
    }

    // A game whose music has settled and whose first splash is over and forgotten.
    private MusicPlayer MusicAtRest()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft(), StackSetup());
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        music.Step(5f);
        _played.Clear();
        return music;
    }

    private void PlaySplashes(params SymbolId[] powers)
    {
        var min = new Vector3(100f, 100f);
        var max = new Vector3(180f, 180f);
        _root.GetComponent<TableView>().Recap.PlaySplashes(powers.Select(power => new PowerSpot(power, min, max)).ToArray());
    }
}
}
