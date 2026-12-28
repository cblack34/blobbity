namespace Blobbity.Player.Tests
{

using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// The background music: which layers a snapshot calls for, how the playlist is read, and that a game starts its tracks.
public class MusicPlayModeTests : TableSessionFixture
{
    private static readonly SeatId SeatOne = new SeatId("seat-1");

    [Test]
    public void TheBedAlwaysPlays_ThePulseJoinsAfterTheFirstClaim_TheSparkleWhenASeatIsOneClaimFromWinning()
    {
        AssertMix(Snapshot(TableStatus.ToAct(SeatOne), 0, 0), bed: true, pulse: false, sparkle: false);
        AssertMix(Snapshot(TableStatus.ToAct(SeatOne), 0, 1), bed: true, pulse: true, sparkle: false);
        AssertMix(Snapshot(TableStatus.ToAct(SeatOne), 2, 0), bed: true, pulse: true, sparkle: false);
        AssertMix(Snapshot(TableStatus.ToAct(SeatOne), 0, 3), bed: true, pulse: true, sparkle: true);
        AssertMix(Snapshot(TableStatus.ToAct(SeatOne), 0, 0, claimsToWin: 1), bed: true, pulse: false, sparkle: true);
        AssertMix(Snapshot(TableStatus.ToAct(SeatOne), 1, 0, claimsToWin: 2), bed: true, pulse: true, sparkle: true);
    }

    [Test]
    public void TheHandOff_DipsTheBedAloneEvenLateInTheGame()
    {
        var mix = MusicMix.For(Snapshot(TableStatus.ToConfirm(SeatOne), 3, 3));

        Assert.That(mix.Bed, Is.True);
        Assert.That(mix.Pulse, Is.False);
        Assert.That(mix.Sparkle, Is.False);
        Assert.That(mix.Dip, Is.True);
    }

    [Test]
    public void WhileTheOutgoingSeatsRecapPlays_TheHandOffHasNoCoverYet_SoTheMusicStaysEarned()
    {
        var pending = new RecapItem[] { new RecapReshuffled(SeatOne) };

        var mix = MusicMix.For(Snapshot(TableStatus.ToConfirm(SeatOne), 0, 3, recap: pending));

        Assert.That((mix.Bed, mix.Pulse, mix.Sparkle, mix.Dip), Is.EqualTo((true, true, true, false)));
    }

    [Test]
    public void AWin_PlaysEveryLayerThenFinishes_AndAnEndedOrStoppedGameIsSilent()
    {
        var won = MusicMix.For(Snapshot(TableStatus.Won(SeatOne), 0, 4));

        Assert.That(won.Bed && won.Pulse && won.Sparkle && won.FadesOut, Is.True);
        foreach (var status in new[] { TableStatus.Ended(), TableStatus.Stopped(StopReason.Refused, "x") })
        {
            var mix = MusicMix.For(Snapshot(status, 3, 3));
            Assert.That(mix.Bed || mix.Pulse || mix.Sparkle || mix.Dip || mix.FadesOut, Is.False, status.Kind.ToString());
        }
    }

    [Test]
    public void ThePlaylistListsOneTrackPerLine_SkippingBlankLinesAndComments()
    {
        var tracks = Playlist.Parse("# the set\r\n\r\n  sunny-splats  \r\n# paused\r\ntiptoe-toys\r\n\r\n");

        Assert.That(tracks, Is.EqualTo(new[] { "sunny-splats", "tiptoe-toys" }));
        Assert.That(Playlist.Parse(""), Is.Empty);
    }

    [Test]
    public void EveryTrackInThePlaylistFile_LoadsAllThreeLayers_ThatPlayStreamedAndInSync()
    {
        var tracks = Playlist.Parse(Resources.Load<TextAsset>("Music/playlist").text);

        Assert.That(tracks, Is.Not.Empty);
        foreach (var track in tracks)
        {
            var clips = MusicPlayer.LoadTrack(track);
            Assert.That(clips, Is.Not.Null, track);
            Assert.That(clips.Select(clip => clip.name), Is.EqualTo(new[] { "bed", "pulse", "sparkle" }), track);
            Assert.That(clips.Select(clip => clip.samples).Distinct().Count(), Is.EqualTo(1), track + " layers must be the same length");
            Assert.That(clips.Select(clip => clip.loadType), Is.All.EqualTo(AudioClipLoadType.Streaming), track);
        }
    }

    [Test]
    public void ATrackMissingALayer_LogsAnErrorNamingTheFile_AndDoesNotLoad()
    {
        LogAssert.Expect(LogType.Error, new Regex("Music/no-such-track/bed"));

        Assert.That(MusicPlayer.LoadTrack("no-such-track"), Is.Null);
    }

    [UnityTest]
    public IEnumerator StartingAGame_StartsTheFirstTrackOnThreeSyncedSources_AndTheNextGameTheNextTrack()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        var tracks = Playlist.Parse(Resources.Load<TextAsset>("Music/playlist").text);

        table.Begin(TableStart.PassAndPlayDraft());

        Assert.That(music.CurrentTrack, Is.EqualTo(tracks[0]), "the game carries on with the track that opened at setup");
        Assert.That(music.Sources.Length, Is.EqualTo(3));
        Assert.That(music.Sources.Select(source => source.clip.name), Is.EqualTo(new[] { "bed", "pulse", "sparkle" }));
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.That(music.Sources.Select(source => source.isPlaying), Is.All.True);
        Assert.That(music.Sources[1].timeSamples, Is.EqualTo(music.Sources[0].timeSamples).Within(4096));
        Assert.That(music.Sources[2].timeSamples, Is.EqualTo(music.Sources[0].timeSamples).Within(4096));

        table.PlayAgain();

        Assert.That(music.CurrentTrack, Is.EqualTo(tracks[1 % tracks.Length]));
    }

    [Test]
    public void TheGameLoadingOnSetup_PlaysTheBedAloneAtItsNormalLevel()
    {
        NewTable();
        var music = _root.AddComponent<MusicPlayer>();

        Assert.That(music.Running && music.Playing, Is.True);
        music.Step(5f);

        Assert.That(music.Sources.Select(source => source.volume), Is.EqualTo(new[] { SoundSettings.DefaultMusicVolume, 0f, 0f }).Within(0.001f));
    }

    [Test]
    public void TheGameLoadingOnTheResumeChoice_PlaysTheBedAlone()
    {
        var table = NewTable();
        table.Begin(TableStart.PassAndPlayDraft());
        Object.DestroyImmediate(_root);
        NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        Assert.That(LiveButton("Resume"), Is.Not.Null, "the resume choice is showing");

        music.Step(5f);

        Assert.That(music.Running && music.Playing, Is.True);
        Assert.That(music.Sources.Select(source => source.volume), Is.EqualTo(new[] { SoundSettings.DefaultMusicVolume, 0f, 0f }).Within(0.001f));
    }

    [Test]
    public void StartingAGameFromSetup_DoesNotRestartTheTrack_AndTheLayersComeInAsEarned()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        var track = music.CurrentTrack;
        var end = music.TrackEnd;
        music.Step(5f);

        table.Begin(TableStart.PassAndPlayDraft());

        Assert.That((music.CurrentTrack, music.TrackEnd), Is.EqualTo((track, end)));
        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(SoundSettings.DefaultMusicVolume * 0.5f).Within(0.001f), "the hand-off dips the bed");
        table.ConfirmIncomingSeat();
        music.Hear(Snapshot(TableStatus.ToAct(SeatOne), 0, 3));
        music.Step(5f);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f));
    }

    [Test]
    public void ReturningToSetupAfterAWin_OrAQuit_BringsTheBedBack()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        music.Step(5f);
        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(13f);
        Assert.That(music.Running, Is.False, "the win has faded out");

        table.NewSetup();
        music.Step(5f);

        Assert.That(music.Running && music.Playing, Is.True);
        Assert.That(music.Sources.Select(source => source.volume), Is.EqualTo(new[] { SoundSettings.DefaultMusicVolume, 0f, 0f }).Within(0.001f));

        table.PlayAgain();
        music.Hear(Snapshot(TableStatus.ToAct(SeatOne), 0, 3));
        music.Step(5f);
        table.NewSetup();
        music.Step(5f);

        Assert.That(music.Sources.Select(source => source.volume), Is.EqualTo(new[] { SoundSettings.DefaultMusicVolume, 0f, 0f }).Within(0.001f));
    }

    [Test]
    public void MutedMusicStaysSilentOnSetup_AndTwoQuietMinutesFadeItOut()
    {
        SoundSettings.MusicMuted = true;
        NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.Step(5f);
        Assert.That(music.Running, Is.True);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f));

        SoundSettings.MusicMuted = false;
        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f));

        music.Step(130f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f), "setup is idle too");
    }

    [Test]
    public void OnceAWinHasPlayedOutOrAnEndedGameHasFaded_TheSourcesStop_UntilTheNextGame()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        music.Step(5f);

        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(3f);
        Assert.That(music.Running, Is.True, "the win is still fading out");
        music.Step(10f);
        Assert.That(music.Running, Is.False);
        Assert.That(music.Sources.Select(source => source.isPlaying), Is.All.False);

        table.PlayAgain();
        Assert.That(music.Running, Is.True);
        music.Step(5f);

        music.Hear(Snapshot(TableStatus.Ended(), 0, 0));
        music.Step(1f);
        Assert.That(music.Running, Is.True, "the layers are still fading");
        music.Step(5f);
        Assert.That(music.Running, Is.False);
    }

    [Test]
    public void TheLayersFadeByVolumeAlone_TheHandOffDipsThemAndAWinPlaysOut()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        var master = SoundSettings.DefaultMusicVolume;

        music.Step(0.75f);
        Assert.That(music.Sources[0].volume, Is.GreaterThan(0f).And.LessThan(master * 0.5f), "the bed fades in, under the hand-off dip");

        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(master * 0.5f).Within(0.001f), "dipped by about 6 dB");
        Assert.That(music.Sources[1].volume, Is.EqualTo(0f));
        Assert.That(music.Sources[2].volume, Is.EqualTo(0f));
        Assert.That(music.Sources.Select(source => source.pitch), Is.All.EqualTo(1f));

        table.ConfirmIncomingSeat();
        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(master).Within(0.001f));

        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(1.6f);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(master).Within(0.001f), "a win plays every layer");

        music.Step(10f);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f), "then fades out");
    }

    [Test]
    public void AWinInTheGapBetweenTracks_StartsTheNextTrackAtOnce_AndPlaysOutOverIt()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        var tracks = Playlist.Parse(Resources.Load<TextAsset>("Music/playlist").text);
        table.Begin(TableStart.PassAndPlayDraft());
        var inTheGap = music.TrackEnd + 0.1;
        music.Step(5f, inTheGap);
        Assert.That(music.Playing, Is.False, "the first track has ended and the gap has begun");

        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(0.1f, inTheGap);

        Assert.That(music.Playing, Is.True);
        Assert.That(music.CurrentTrack, Is.EqualTo(tracks[1 % tracks.Length]));
        music.Step(2.5f, inTheGap);
        Assert.That(music.Running, Is.True, "the win has not yet started to fade, as the track has only just begun");
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f), "the hold counts from the audible start");
        music.Step(1f, inTheGap);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.GreaterThan(0f));
        music.Step(10f, inTheGap);
        Assert.That(music.Running, Is.False, "then it fades out and stops");
    }

    [Test]
    public void AfterATrackEnds_TheNextOneStartsOnceTheGapHasPassed_AndThePlaylistWraps()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        var tracks = Playlist.Parse(Resources.Load<TextAsset>("Music/playlist").text);
        table.Begin(TableStart.PassAndPlayDraft());

        for (var played = 1; played <= tracks.Length; played++)
        {
            var end = music.TrackEnd;
            music.Step(1f, end + 0.5);
            var now = end + 3.8;
            music.Step(1f, now);
            Assert.That(music.Playing, Is.False, "the gap is 5 s or more, and the next track is scheduled 1 s ahead");
            while (!music.Playing && now < end + 14)
            {
                now += 0.1;
                music.Step(0.1f, now);
            }

            Assert.That(music.Playing, Is.True, "the gap is under 13 s");
            Assert.That(music.CurrentTrack, Is.EqualTo(tracks[played % tracks.Length]));
            var clip = MusicPlayer.LoadTrack(music.CurrentTrack)[0];
            var start = music.TrackEnd - clip.samples / (double)clip.frequency;
            Assert.That(start, Is.InRange(end + 5, end + 13));
            Assert.That(start - now, Is.InRange(0.85, 1.001), "scheduled a second ahead at its place in the gap, not for when it was noticed");
        }
    }

    [Test]
    public void APulseEarnedAlone_PlaysThePulseLayer_AndASparkleEarnedTooPlaysTheSparkleLayer()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        var master = SoundSettings.DefaultMusicVolume;

        music.Hear(Snapshot(TableStatus.ToAct(SeatOne), 0, 1));
        music.Step(5f);
        Assert.That(music.Sources.Select(source => source.volume), Is.EqualTo(new[] { master, master, 0f }).Within(0.001f));

        music.Hear(Snapshot(TableStatus.ToAct(SeatOne), 0, 3));
        music.Step(5f);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(master).Within(0.001f));
    }

    [Test]
    public void AWinAfterTheIdleFade_StillPlaysEveryLayerAtFullVolume()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        music.Step(5f);
        music.Step(130f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f));

        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(1.5f);

        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f), "a win plays every layer");
    }

    [Test]
    public void AWinWhileTheFirstTrackIsStillScheduledAhead_HoldsFromTheAudibleStart()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());

        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(2.5f);

        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f), "the track is not audible yet, so the hold has not run out");
    }

    [Test]
    public void AFinaleThatCrossesATrackBoundary_KeepsFadingOut_InsteadOfStartingOver()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        var playing = music.CurrentTrack;
        var beforeTheEnd = music.TrackEnd - 100;
        music.Step(5f, beforeTheEnd);
        music.Hear(Snapshot(TableStatus.Won(SeatOne), 0, 4));
        music.Step(3f, beforeTheEnd);
        var fading = music.Sources[0].volume;
        Assert.That(fading, Is.GreaterThan(0f).And.LessThan(SoundSettings.DefaultMusicVolume), "the win is mid-fade");

        music.Step(0.5f, music.TrackEnd + 0.1);
        music.Step(0.5f, music.TrackEnd + 0.1);

        Assert.That(music.Sources[0].volume, Is.LessThan(fading), "it kept fading across the boundary");
        Assert.That(music.CurrentTrack, Is.EqualTo(playing), "and no next track started under it");
        music.Step(1f, music.TrackEnd + 0.1);
        Assert.That(music.Running, Is.False);
    }

    [Test]
    public void APressCountsAsInput_SoAViewOnlyMoveKeepsTheMusicFromFading_AndBringsItBackFromAFade()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        music.Step(5f);

        music.Step(100f);
        music.Touched();
        music.Step(100f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f), "200 s have passed, but a press came 100 s ago");

        music.Step(30f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f), "20 s past two quiet minutes");
        music.Touched();
        music.Step(1.5f);
        Assert.That(music.Sources[0].volume, Is.GreaterThan(0f));
    }

    [UnityTest]
    public IEnumerator APointerPress_IsTakenAsInput()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        music.Step(5f);
        music.Step(130f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f));

        yield return WithLiveInput<Mouse>(table, (camera, mouse) => PressAndCheck(music, mouse));
    }

    // WithLiveInput's own renders reset the idle timer, so the quiet is set again here, right before the press.
    private static IEnumerator PressAndCheck(MusicPlayer music, Mouse mouse)
    {
        music.Step(130f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f));
        yield return Hold(mouse, new Vector2(10f, 10f));
        music.Step(1.5f);
        Assert.That(music.Sources[0].volume, Is.GreaterThan(0f), "the press brought the music back");
        yield return Release(mouse, new Vector2(10f, 10f));
    }

    [Test]
    public void TheMusicSettings_ScaleAndMuteTheMusic_WhileTwoQuietMinutesFadeItOutUntilTheNextSnapshot()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        music.Step(5f);

        SoundSettings.MusicVolume = 0.2f;
        music.Step(0f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0.2f).Within(0.001f));

        SoundSettings.MusicMuted = true;
        music.Step(0f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f));
        SoundSettings.MusicMuted = false;

        music.Step(130f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f), "no snapshot for two minutes fades it out");

        music.Hear(table.Snapshot);
        music.Step(1.5f);
        Assert.That(music.Sources[0].volume, Is.GreaterThan(0f).And.LessThan(0.2f), "the next snapshot brings it back gently");
        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0.2f).Within(0.001f));
    }

    [Test]
    public void WhenOtherAudioIsPlaying_TheMusicStaysSilent_ButKeepsItsTrackRunning()
    {
        var other = true;
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = _ => other;

        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        music.Step(1f);
        music.Step(5f);

        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f));
        Assert.That(music.Playing, Is.True, "the track is scheduled all the same");
    }

    [Test]
    public void WhenTheOtherAudioStops_TheMusicFadesBackIn()
    {
        var other = true;
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = _ => other;
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        music.Step(5f);
        other = false;

        music.Step(0.5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(0f), "it is asked about once a second");

        music.Step(0.5f);
        Assert.That(music.Sources[0].volume, Is.GreaterThan(0f).And.LessThan(SoundSettings.DefaultMusicVolume));

        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f));
    }

    [Test]
    public void WhenOtherAudioStartsMidTrack_TheMusicFadesOut_AndTheTrackKeepsRunning()
    {
        var other = false;
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = _ => other;
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        music.Step(5f);
        Assert.That(music.Sources[0].volume, Is.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f));
        var track = music.CurrentTrack;
        other = true;

        music.Step(1f);
        Assert.That(music.Sources[0].volume, Is.GreaterThan(0f).And.LessThan(SoundSettings.DefaultMusicVolume));

        music.Step(5f);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f));
        Assert.That(music.Playing && music.CurrentTrack == track, Is.True);
    }

    [Test]
    public void LayersEarnedWhileOtherAudioPlays_ComeInWithTheMusic_WhenItEnds()
    {
        var other = true;
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = _ => other;
        table.Begin(TableStart.PassAndPlayDraft());
        music.Hear(Snapshot(TableStatus.ToAct(SeatOne), 0, 3));
        music.Step(5f);
        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f));
        other = false;

        music.Step(1f);
        music.Step(5f);

        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(SoundSettings.DefaultMusicVolume).Within(0.001f));
    }

    [Test]
    public void WhereOtherAudioCannotBeToldWhileTheMusicSounds_TheLastAnswerHolds()
    {
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = ourMusicSounding => ourMusicSounding ? (bool?)null : true;
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        var clip = MusicPlayer.LoadTrack(music.CurrentTrack)[0];
        var start = music.TrackEnd - clip.samples / (double)clip.frequency;

        music.Step(0.6f, start - 0.5);
        music.Step(5f, start + 5);
        music.Step(5f, start + 10);

        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f), "asked at the track's start, not again while it sounds");
    }

    [Test]
    public void WhereOtherAudioCannotBeToldWhileTheMusicSounds_AudioThatStartsJustBeforeTheTrackStillMutesIt()
    {
        var other = false;
        var table = NewTable();
        var music = _root.AddComponent<MusicPlayer>();
        music.OtherAudioPlaying = ourMusicSounding => ourMusicSounding ? (bool?)null : other;
        table.Begin(TableStart.PassAndPlayDraft());
        table.ConfirmIncomingSeat();
        var clip = MusicPlayer.LoadTrack(music.CurrentTrack)[0];
        var start = music.TrackEnd - clip.samples / (double)clip.frequency;
        music.Step(0.5f, start - 0.5);
        other = true;

        music.Step(0.4f, start - 0.1);
        music.Step(5f, start + 5);

        Assert.That(music.Sources.Select(source => source.volume), Is.All.EqualTo(0f), "asked once more as the track starts, as it cannot be asked after");
    }

    private static void AssertMix(TableSnapshot snapshot, bool bed, bool pulse, bool sparkle)
    {
        var mix = MusicMix.For(snapshot);
        Assert.That((mix.Bed, mix.Pulse, mix.Sparkle), Is.EqualTo((bed, pulse, sparkle)));
        Assert.That(mix.Dip || mix.FadesOut, Is.False);
    }

    // A table of two seats with the given claims each; the first seat is the viewer.
    private static TableSnapshot Snapshot(TableStatus status, int firstClaims, int secondClaims, int claimsToWin = 4, RecapItem[] recap = null)
    {
        var seats = new[] { firstClaims, secondClaims }
            .Select((count, seat) => new SeatClaims(
                new SeatId("seat-" + (seat + 1)),
                Enumerable.Range(0, count).Select(i => new BlobbityCard(new BlobbityId("c" + seat + "-" + i), BlobbityPattern.Row, OrdinaryCatalog.Purple)).ToArray()))
            .ToArray();
        var view = new SeatView(
            SeatOne,
            new BlobbityCard[0],
            seats,
            new BoardView(new OccupiedTile[0], new OccupiedCell[0]),
            SeatOne,
            false,
            null,
            new PowerCharge[0],
            false,
            new TileId[0],
            claimsToWin,
            new SymbolId[0]);
        return new TableSnapshot(view, false, false, true, new LegalPlacement[0], new PowerTargets[0], 0, status, TableNotice.None, SeatOne, recap ?? new RecapItem[0]);
    }
}
}
