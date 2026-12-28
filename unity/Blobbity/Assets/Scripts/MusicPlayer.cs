namespace Blobbity.Player
{

using System.Linq;
using Blobbity.App;
using UnityEngine;
using UnityEngine.InputSystem;

// Plays the playlist's tracks one after another from the moment the game loads: the bed alone at setup and the resume choice, then the layers a game earns. A track is three layers (bed, pulse, sparkle) started together, so they stay in
// sync; the layers the game has not earned yet play at volume 0, and a layer comes in by fading its volume up. Pitch and tempo never change.
[RequireComponent(typeof(TableSession))]
public sealed class MusicPlayer : MonoBehaviour
{
    private const string PlaylistFile = "Music/playlist";
    private const float LayerFadeSeconds = 1.5f;
    private const float DipVolume = 0.5f;
    private const float SfxDuckVolume = 0.7f;
    private const float SfxDuckAttackSeconds = 0.05f;
    private const float SfxDuckReleaseSeconds = 0.3f;
    private const float FinaleHoldSeconds = 2f;
    private const float FinaleFadeSeconds = 4f;
    private const float IdleSeconds = 120f;
    private const float IdleFadeSeconds = 3f;
    private const float OtherAudioPollSeconds = 1f;
    private const float MinGapSeconds = 5f;
    private const float MaxGapSeconds = 13f;

    // A scheduled start needs time ahead for the streams to open and buffer.
    private const double StartLeadSeconds = 1.0;

    private static readonly string[] LayerNames = { "bed", "pulse", "sparkle" };

    private readonly float[] _layerVolume = new float[LayerNames.Length];
    private AudioSource[] _sources;
    private string[] _playlist = new string[0];
    private int _nextTrack;
    private bool _running;
    private bool _playing;
    private bool _atSetup;
    private double _trackStart;
    private double _trackEnd;
    private double _now;
    private double _nextTrackAt;
    private MusicMix _mix;
    private float _dipVolume = 1f;
    private float _sfxDuckVolume = 1f;
    private float _sfxSeconds;
    private double _sfxEnd;
    private float _fadeVolume = 1f;
    private float _otherAudioVolume = 1f;
    private float _otherAudioPollSeconds;
    private bool _otherAudioPlaying;
    private float _idleSeconds;
    private float _finaleSeconds;

    // Asked whether our own audio, music or a sound effect, is sounding; null when it cannot be told then.
    internal System.Func<bool, bool?> OtherAudioPlaying { get; set; } = OtherAudio.IsPlaying;

    internal AudioSource[] Sources => _sources;

    // True while another app's audio is believed to be playing, so the music is held silent.
    internal bool OtherAudioMuting => _otherAudioPlaying;

    internal string CurrentTrack { get; private set; }

    internal bool Running => _running;

    internal bool Playing => _playing;

    internal double TrackEnd => _trackEnd;

    private void Awake()
    {
        _sources = new AudioSource[LayerNames.Length];
        for (var i = 0; i < _sources.Length; i++)
        {
            _sources[i] = gameObject.AddComponent<AudioSource>();
            _sources[i].playOnAwake = false;
            _sources[i].loop = false;
            _sources[i].spatialBlend = 0f;
            _sources[i].volume = 0f;
        }

        var session = GetComponent<TableSession>();
        session.GameStarted += StartGame;
        session.SnapshotRendered += Hear;
        session.SetupShown += StartSetup;
        StartSetup();
    }

    private void Update()
    {
        if (Pointer.current is { } pointer && pointer.press.wasPressedThisFrame)
        {
            Touched();
        }

        Step(Time.unscaledDeltaTime);
    }

    internal void Step(float seconds) => Step(seconds, AudioSettings.dspTime);

    internal void Step(float seconds, double now)
    {
        _now = now;
        if (_running)
        {
            Listen(seconds);
            Advance(now);
        }

        Fade(seconds);
        if (_running && IsFinished())
        {
            Stop();
        }
    }

    // After a win has played out or an ended game has faded, nothing is audible; stop the streams until the next game.
    private bool IsFinished() => _mix.FadesOut ? _fadeVolume <= 0f : !_mix.Bed && _layerVolume.All(volume => volume <= 0f);

    private void Stop()
    {
        _running = false;
        _playing = false;
        foreach (var source in _sources)
        {
            source.Stop();
        }
    }

    private void StartSetup() => Begin(MusicMix.Setup(), atSetup: true);

    // A game that opens on the setup music carries on with its track; any other new game starts the next track in the playlist.
    private void StartGame(TableSnapshot first)
    {
        if (_atSetup && _running)
        {
            _atSetup = false;
            Hear(first);
            return;
        }

        Begin(MusicMix.For(first), atSetup: false);
    }

    private static string[] LoadPlaylist()
    {
        var file = Resources.Load<TextAsset>(PlaylistFile);
        if (file == null)
        {
            Debug.LogError("Missing playlist Resources/" + PlaylistFile + ".txt.");
        }

        var tracks = file == null ? new string[0] : Playlist.Parse(file.text);
        if (file != null && tracks.Length == 0)
        {
            Debug.LogError("Resources/" + PlaylistFile + ".txt lists no tracks.");
        }

        return tracks;
    }

    private void Begin(MusicMix mix, bool atSetup)
    {
        _playlist = LoadPlaylist();
        Stop();
        _atSetup = atSetup;
        _mix = mix;
        System.Array.Clear(_layerVolume, 0, _layerVolume.Length);
        _dipVolume = 1f;
        _fadeVolume = 1f;
        _idleSeconds = 0f;
        _finaleSeconds = 0f;
        _running = true;
        _now = AudioSettings.dspTime;
        _otherAudioPlaying = OtherAudioPlaying(OurAudioSounding) ?? _otherAudioPlaying;
        _otherAudioVolume = _otherAudioPlaying ? 0f : 1f;
        _otherAudioPollSeconds = 0f;
        _nextTrackAt = _now + StartLeadSeconds;
        Advance(_now);
    }

    internal void Hear(TableSnapshot snapshot)
    {
        var next = MusicMix.For(snapshot);
        if (next.FadesOut && !_mix.FadesOut)
        {
            // The finale hold waits for the audio, which is scheduled ahead: the running track's start, or the one a win in the gap starts now.
            _finaleSeconds = -Mathf.Max(0f, (float)(_playing ? _trackStart - _now : StartLeadSeconds));
        }

        _mix = next;
        _idleSeconds = 0f;
    }

    // The music stays out of other audio: it is asked every second, and once more in the step before a track starts, the last time it can be told
    // where it cannot be asked while the music sounds. The music fades away when the other audio begins and back when it ends. The layers, the
    // timing and the sync carry on silent underneath.
    private void Listen(float seconds)
    {
        _otherAudioPollSeconds += seconds;
        var startsThisStep = _playing && _now < _trackStart && _now + seconds >= _trackStart;
        if (startsThisStep || _otherAudioPollSeconds >= OtherAudioPollSeconds)
        {
            _otherAudioPollSeconds = 0f;
            _otherAudioPlaying = OtherAudioPlaying(OurAudioSounding) ?? _otherAudioPlaying;
        }
    }

    // A sound effect counts until its end on the audio clock, not the frame countdown the duck uses, which can run out a frame early.
    private bool OurAudioSounding => (_playing && _now >= _trackStart) || _sfxSeconds > 0f || AudioSettings.dspTime < _sfxEnd;

    // A sound effect of this length starts: the music ducks under it, and counts it among our own audio.
    internal void SfxStarted(float seconds)
    {
        _sfxSeconds = Mathf.Max(_sfxSeconds, seconds);
        _sfxEnd = System.Math.Max(_sfxEnd, AudioSettings.dspTime + seconds);
    }

    // Any press counts as input, even one that only previews a move and so draws no new snapshot.
    internal void Touched() => _idleSeconds = 0f;

    private void Advance(double now)
    {
        if (_playing && now >= _trackEnd)
        {
            _playing = false;
            _nextTrackAt = _trackEnd + Random.Range(MinGapSeconds, MaxGapSeconds);
        }
        else if (!_playing && _mix.FadesOut && _finaleSeconds < 0f)
        {
            // A win in the gap between tracks plays out over a track that starts now, not the next one in line; a finale that is already running
            // when its track ends has a hold at or past 0 and just keeps fading.
            _running = StartNextTrack(now + StartLeadSeconds);
        }
        else if (!_playing && now + StartLeadSeconds >= _nextTrackAt)
        {
            _running = StartNextTrack(_nextTrackAt);
        }
    }

    // False when no track in the playlist could be loaded; each broken one has logged its missing layer.
    private bool StartNextTrack(double startAt)
    {
        for (var tried = 0; tried < _playlist.Length; tried++)
        {
            var track = _playlist[_nextTrack % _playlist.Length];
            _nextTrack = (_nextTrack + 1) % _playlist.Length;
            var clips = LoadTrack(track);
            if (clips == null)
            {
                continue;
            }

            for (var i = 0; i < _sources.Length; i++)
            {
                _sources[i].clip = clips[i];
                _sources[i].PlayScheduled(startAt);
            }

            CurrentTrack = track;
            _trackStart = startAt;
            _trackEnd = startAt + (double)clips[0].samples / clips[0].frequency;
            _playing = true;
            return true;
        }

        return false;
    }

    // Null, after an error naming the file, when a layer is missing: a track that plays short of a layer would be silent about it.
    internal static AudioClip[] LoadTrack(string track)
    {
        var clips = new AudioClip[LayerNames.Length];
        for (var i = 0; i < clips.Length; i++)
        {
            var path = "Music/" + track + "/" + LayerNames[i];
            clips[i] = Resources.Load<AudioClip>(path);
            if (clips[i] == null)
            {
                Debug.LogError("Missing music layer Resources/" + path + ".ogg.");
                return null;
            }
        }

        return clips;
    }

    private bool IsOn(int layer) => layer == 0 ? _mix.Bed : layer == 1 ? _mix.Pulse : _mix.Sparkle;

    private void Fade(float seconds)
    {
        for (var i = 0; i < _layerVolume.Length; i++)
        {
            _layerVolume[i] = Mathf.MoveTowards(_layerVolume[i], IsOn(i) ? 1f : 0f, seconds / LayerFadeSeconds);
        }

        _dipVolume = Mathf.MoveTowards(_dipVolume, _mix.Dip ? DipVolume : 1f, seconds / LayerFadeSeconds);

        _idleSeconds += seconds;
        _finaleSeconds = _mix.FadesOut ? _finaleSeconds + seconds : 0f;
        var fadingOut = _idleSeconds >= IdleSeconds || _finaleSeconds >= FinaleHoldSeconds;
        _fadeVolume = Mathf.MoveTowards(_fadeVolume, fadingOut ? 0f : 1f, seconds / (_mix.FadesOut ? (fadingOut ? FinaleFadeSeconds : LayerFadeSeconds) : IdleFadeSeconds));

        _otherAudioVolume = Mathf.MoveTowards(_otherAudioVolume, _otherAudioPlaying ? 0f : 1f, seconds / LayerFadeSeconds);

        // The duck is quick: it comes in over about 50 ms, since a sound effect is short, and goes out over about 300 ms.
        _sfxSeconds = Mathf.Max(0f, _sfxSeconds - seconds);
        // Silenced effects, muted or at zero mid-sound, release the music at once.
        var ducking = _sfxSeconds > 0f && SoundSettings.SfxLevel > 0f;
        _sfxDuckVolume = Mathf.MoveTowards(_sfxDuckVolume, ducking ? SfxDuckVolume : 1f, seconds * (1f - SfxDuckVolume) / (ducking ? SfxDuckAttackSeconds : SfxDuckReleaseSeconds));

        var level = SoundSettings.MusicLevel;
        for (var i = 0; i < _sources.Length; i++)
        {
            _sources[i].volume = _layerVolume[i] * _dipVolume * _sfxDuckVolume * _fadeVolume * _otherAudioVolume * level;
        }
    }
}
}
