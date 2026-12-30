namespace Blobbity.Player
{

using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// The phone's own tap. Light is a tick for a move; Strong is a heavier knock for a claim; Win is three long buzzes of about 0.4 s, 0.6 s apart. The editor and desktop have none.
internal static class HapticsDevice
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void BlobbityHaptic(int strength);

    public static void Fire(HapticStrength strength) => BlobbityHaptic((int)strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
    // android.os.VibrationEffect: EFFECT_TICK and EFFECT_HEAVY_CLICK from API 29, a one-shot buzz from API 26, a plain buzz before that.
    private const int TickEffect = 2;
    private const int HeavyClickEffect = 5;
    private const int PredefinedApi = 29;
    private const int OneShotApi = 26;
    private const int DefaultAmplitude = -1;
    private const long LightMillis = 15L;
    private const long StrongMillis = 40L;
    private const int NoRepeat = -1;
    private static readonly long[] WinTimings = { 0L, 400L, 200L, 400L, 200L, 400L };
    private static readonly int[] WinAmplitudes = { 0, 255, 0, 255, 0, 255 };

    private static AndroidJavaObject _vibrator;
    private static int _api;

    public static void Fire(HapticStrength strength)
    {
        var win = strength == HapticStrength.Win;
        var strong = strength != HapticStrength.Light;
        var millis = strong ? StrongMillis : LightMillis;
        try
        {
            if (_vibrator == null)
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                _api = version.GetStatic<int>("SDK_INT");
            }

            if (_api < OneShotApi)
            {
                if (win)
                {
                    _vibrator.Call("vibrate", WinTimings, NoRepeat);
                }
                else
                {
                    _vibrator.Call("vibrate", millis);
                }

                return;
            }

            using var effects = new AndroidJavaClass("android.os.VibrationEffect");
            using var effect = win
                ? effects.CallStatic<AndroidJavaObject>("createWaveform", WinTimings, WinAmplitudes, NoRepeat)
                : _api >= PredefinedApi
                    ? effects.CallStatic<AndroidJavaObject>("createPredefined", strong ? HeavyClickEffect : TickEffect)
                    : effects.CallStatic<AndroidJavaObject>("createOneShot", millis, DefaultAmplitude);
            _vibrator.Call("vibrate", effect);
        }
        catch (AndroidJavaException e)
        {
            Debug.LogWarning("Could not vibrate: " + e.Message);
        }
    }
#else
    public static void Fire(HapticStrength strength)
    {
    }
#endif
}
}
