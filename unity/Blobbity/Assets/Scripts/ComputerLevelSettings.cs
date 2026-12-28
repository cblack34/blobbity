namespace Blobbity.Player
{

using Blobbity.App;
using UnityEngine;

// The computer's level, chosen on setup and saved across launches. The App table takes it from the TableStart; the player only passes it.
public static class ComputerLevelSettings
{
    private const string Key = "computer.level";

    private static ComputerLevel _level = ComputerLevel.Normal;

    public static ComputerLevel Level
    {
        get => _level;
        set
        {
            _level = value;
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
        }
    }

    // Forgets the saved level and goes back to Normal; tests use it to leave nothing behind.
    internal static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        Reload();
    }

    // Reads the saved level again, as a new launch would.
    internal static void Reload() =>
        _level = PlayerPrefs.GetInt(Key, (int)ComputerLevel.Normal) == (int)ComputerLevel.Easy ? ComputerLevel.Easy : ComputerLevel.Normal;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load() => Reload();
}
}
