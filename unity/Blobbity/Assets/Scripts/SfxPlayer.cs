namespace Blobbity.Player
{

using System;
using System.Collections.Generic;
using Blobbity.App;
using Blobbity.Rules;
using UnityEngine;

// Plays a short sound for what the table shows. A recap item sounds as it starts playing, and the acting player's own move is replayed in their
// recap too, so every move sounds here once and nowhere else. The drawn tile's spin, and each turn of a board tile before a rotate is confirmed, sound the moment they are taken, and each power splash
// sounds as it starts, with a voice saying the power's name: the first time each power shows in a game, every time in the tutorial.
// A sound goes only with something on screen: no reshuffle or menu has one, bar the sample the sound panel plays.
[RequireComponent(typeof(TableSession))]
public sealed class SfxPlayer : MonoBehaviour
{
    private const string Folder = "Sfx/";
    private const string VoiceFolder = "Voice/en/";
    private const int Voices = 4;

    // Every sound this plays, by file name under Resources/Sfx.
    internal static readonly string[] Names = { "place", "rotate", "stack", "bounce", "rotate-power", "claim", "win", "power-reveal" };

    internal const string ClaimSound = "claim";
    internal const string WinSound = "win";

    // The powers that have a voice, by file name under Resources/Voice/en.
    internal static readonly string[] VoiceNames = { "rotate", "stack", "bounce" };

    private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
    private AudioSource[] _voices;
    private int _nextVoice;
    private readonly HashSet<string> _heard = new HashSet<string>();
    private MusicPlayer _music;

    // Raised with the sound's file name each time one sounds.
    internal event Action<string> Played;

    // The sound for an item of a recap, null for none. A run of claims sounds once, at its first, and none when the run ends in the win.
    internal static string NameFor(IReadOnlyList<RecapItem> items, int index)
    {
        switch (items[index])
        {
            case RecapPlaced placed:
                return placed.Covered ? "stack" : "place";
            case RecapRotated:
                return "rotate-power";
            case RecapBounced:
                return "bounce";
            case RecapClaimed:
                return StartsAClaimingRun(items, index) && !RunEndsInWin(items, index) ? ClaimSound : null;
            case RecapWon:
                return WinSound;
            default:
                return null;
        }
    }

    private static bool StartsAClaimingRun(IReadOnlyList<RecapItem> items, int index) => index == 0 || items[index - 1] is not RecapClaimed;

    private static bool RunEndsInWin(IReadOnlyList<RecapItem> items, int index)
    {
        var end = index;
        while (end < items.Count && items[end] is RecapClaimed)
        {
            end++;
        }

        return end < items.Count && items[end] is RecapWon;
    }

    private void Awake()
    {
        _voices = new AudioSource[Voices];
        for (var i = 0; i < _voices.Length; i++)
        {
            _voices[i] = gameObject.AddComponent<AudioSource>();
            _voices[i].playOnAwake = false;
            _voices[i].loop = false;
            _voices[i].spatialBlend = 0f;
        }

        // Loaded up front, so a missing file shows at once and the first play does not stall.
        Load(Folder, Names, "");
        Load(VoiceFolder, VoiceNames, VoiceFolder);

        var session = GetComponent<TableSession>();
        session.QuarterTurnsChanged += () => Play("rotate");
        session.PowerTurned += () => Play("rotate");
        session.RecapItemStarted += (items, index) => Play(NameFor(items, index));
        session.GameStarted += _ => _heard.Clear();
        session.SplashStarted += power =>
        {
            Play("power-reveal");
            Say(power, session.IsTeaching);
        };
        // The sound panel plays a sound as the sound-effect level is set, so the player hears it.
        session.SoundSampleRequested += () => Play("place");
    }

    private void Load(string folder, string[] names, string keyPrefix)
    {
        foreach (var name in names)
        {
            var clip = Resources.Load<AudioClip>(folder + name);
            if (clip == null)
            {
                Debug.LogError("Missing sound Resources/" + folder + name + ".ogg.");
                continue;
            }

            _clips[keyPrefix + name] = clip;
        }
    }

    // A power counts as heard only once its name has sounded, so a muted game still hears it when the sound comes back.
    private void Say(SymbolId power, bool teaching)
    {
        var name = VoiceFolder + power.Value;
        if ((teaching || !_heard.Contains(name)) && Play(name))
        {
            _heard.Add(name);
        }
    }

    // A change to the sound-effect volume or mute reaches sounds already playing, such as the three-second win.
    private void Update()
    {
        var level = SoundSettings.SfxLevel;
        foreach (var voice in _voices)
        {
            if (voice.isPlaying)
            {
                voice.volume = level;
            }
        }
    }

    internal bool Play(string name)
    {
        var level = SoundSettings.SfxLevel;
        if (name == null || level <= 0f || AudioListener.volume <= 0f || !_clips.TryGetValue(name, out var clip))
        {
            return false;
        }

        var voice = FreeVoice();
        voice.clip = clip;
        voice.volume = level;
        voice.Play();
        // Looked up when first needed, so the music may be added after the sound effects.
        if (_music == null)
        {
            _music = GetComponent<MusicPlayer>();
        }

        if (_music != null)
        {
            _music.SfxStarted(clip.length);
        }

        Played?.Invoke(name);
        return true;
    }

    // A source that is not sounding, so an effect still playing is never cut off; only when all are busy does the oldest give way.
    private AudioSource FreeVoice()
    {
        for (var i = 0; i < _voices.Length; i++)
        {
            var voice = _voices[(_nextVoice + i) % _voices.Length];
            if (!voice.isPlaying)
            {
                _nextVoice = (_nextVoice + i + 1) % _voices.Length;
                return voice;
            }
        }

        var oldest = _voices[_nextVoice];
        _nextVoice = (_nextVoice + 1) % _voices.Length;
        return oldest;
    }
}
}
