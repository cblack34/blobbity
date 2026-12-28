namespace Blobbity.Player
{

using System;
using System.Collections.Generic;
using Blobbity.App;
using UnityEngine;

// Plays a short sound for what the table shows. A recap item sounds as it starts playing, and the acting player's own move is replayed in their
// recap too, so every move sounds here once and nowhere else. The drawn tile's spin sounds the moment the table takes it, and each power splash
// sounds as it starts. A sound goes only with something on screen: no reshuffle or menu has one, bar the sample the sound panel plays.
[RequireComponent(typeof(TableSession))]
public sealed class SfxPlayer : MonoBehaviour
{
    private const string Folder = "Sfx/";
    private const int Voices = 4;

    // Every sound this plays, by file name under Resources/Sfx.
    internal static readonly string[] Names = { "place", "rotate", "stack", "bounce", "rotate-power", "claim", "win", "power-reveal" };

    private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
    private AudioSource[] _voices;
    private int _nextVoice;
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
                return StartsAClaimingRun(items, index) && !RunEndsInWin(items, index) ? "claim" : null;
            case RecapWon:
                return "win";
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
        foreach (var name in Names)
        {
            var clip = Resources.Load<AudioClip>(Folder + name);
            if (clip == null)
            {
                Debug.LogError("Missing sound effect Resources/" + Folder + name + ".ogg.");
                continue;
            }

            _clips[name] = clip;
        }

        var session = GetComponent<TableSession>();
        session.QuarterTurnsChanged += () => Play("rotate");
        session.RecapItemStarted += (items, index) => Play(NameFor(items, index));
        session.SplashStarted += _ => Play("power-reveal");
        // The sound panel plays a sound as the sound-effect level is set, so the player hears it.
        session.SoundSampleRequested += () => Play("place");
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

    internal void Play(string name)
    {
        var level = SoundSettings.SfxLevel;
        if (name == null || level <= 0f || !_clips.TryGetValue(name, out var clip))
        {
            return;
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
