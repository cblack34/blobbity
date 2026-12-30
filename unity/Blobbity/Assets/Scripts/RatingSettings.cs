namespace Blobbity.Player
{

using UnityEngine;

// The games-played count when the player was last asked for a rating, kept across launches; 0 if never.
internal static class RatingSettings
{
    private const string Key = "rating.askedAt";

    public static int AskedAt
    {
        get => PlayerPrefs.GetInt(Key, 0);
        set
        {
            PlayerPrefs.SetInt(Key, value);
            PlayerPrefs.Save();
        }
    }

    // Tests use it to leave nothing behind.
    internal static void Reset() => PlayerPrefs.DeleteKey(Key);
}
}
