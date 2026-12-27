namespace Blobbity.Player
{

using UnityEngine;

// The player's sound levels, saved across launches: an overall volume over everything, and a volume and mute each for the music and the sound
// effects. The settings screen (#135) sets them; the music and the sound effects read them. The overall volume is AudioListener.volume, which
// scales everything the game plays.
public static class SoundSettings
{
    public const float DefaultOverallVolume = 1f;
    public const float DefaultMusicVolume = 0.5f;
    public const float DefaultSfxVolume = 1f;

    private const string OverallKey = "sound.overall";
    private const string MusicKey = "sound.music";
    private const string MusicMutedKey = "sound.music.muted";
    private const string SfxKey = "sound.sfx";
    private const string SfxMutedKey = "sound.sfx.muted";

    private static float _overall = DefaultOverallVolume;
    private static float _music = DefaultMusicVolume;
    private static bool _musicMuted;
    private static float _sfx = DefaultSfxVolume;
    private static bool _sfxMuted;

    // 0 to 1, for the music and the sound effects together.
    public static float OverallVolume
    {
        get => _overall;
        set
        {
            _overall = Mathf.Clamp01(value);
            AudioListener.volume = _overall;
            Save(OverallKey, _overall);
        }
    }

    // 0 to 1. A mute keeps the music running underneath.
    public static float MusicVolume
    {
        get => _music;
        set => Save(MusicKey, _music = Mathf.Clamp01(value));
    }

    public static bool MusicMuted
    {
        get => _musicMuted;
        set => Save(MusicMutedKey, (_musicMuted = value) ? 1 : 0);
    }

    // 0 to 1.
    public static float SfxVolume
    {
        get => _sfx;
        set => Save(SfxKey, _sfx = Mathf.Clamp01(value));
    }

    public static bool SfxMuted
    {
        get => _sfxMuted;
        set => Save(SfxMutedKey, (_sfxMuted = value) ? 1 : 0);
    }

    internal static float MusicLevel => _musicMuted ? 0f : _music;

    internal static float SfxLevel => _sfxMuted ? 0f : _sfx;

    // The saved levels, the overall volume among them, are in force from launch, before any scene's audio starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load() => Reload();

    // Forgets the saved levels and goes back to the defaults; tests use it to leave nothing behind.
    internal static void Reset()
    {
        foreach (var key in new[] { OverallKey, MusicKey, MusicMutedKey, SfxKey, SfxMutedKey })
        {
            PlayerPrefs.DeleteKey(key);
        }

        Reload();
    }

    // Reads the saved levels again, as a new launch would.
    internal static void Reload()
    {
        _overall = PlayerPrefs.GetFloat(OverallKey, DefaultOverallVolume);
        _music = PlayerPrefs.GetFloat(MusicKey, DefaultMusicVolume);
        _musicMuted = PlayerPrefs.GetInt(MusicMutedKey, 0) != 0;
        _sfx = PlayerPrefs.GetFloat(SfxKey, DefaultSfxVolume);
        _sfxMuted = PlayerPrefs.GetInt(SfxMutedKey, 0) != 0;
        AudioListener.volume = _overall;
    }

    private static void Save(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    private static void Save(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }
}
}
