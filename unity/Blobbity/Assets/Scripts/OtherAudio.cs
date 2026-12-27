namespace Blobbity.Player
{

using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Whether the player has other audio going, such as their own music or a podcast, which the game's music should stay out of.
internal static class OtherAudio
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern int BlobbityOtherAudioPlaying();

    // True while another app's non-mixable audio plays. It does not hear the game's own mixable audio, so it can be asked at any time.
    public static bool? IsPlaying(bool ourAudioSounding) => BlobbityOtherAudioPlaying() != 0;
#elif UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject _audioManager;

    // AudioManager.isMusicActive counts the game's own music and sound effects too, so it can only be asked while both are silent; null when it cannot be told.
    public static bool? IsPlaying(bool ourAudioSounding)
    {
        if (ourAudioSounding)
        {
            return null;
        }

        try
        {
            if (_audioManager == null)
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _audioManager = activity.Call<AndroidJavaObject>("getSystemService", "audio");
            }

            return _audioManager.Call<bool>("isMusicActive");
        }
        catch (AndroidJavaException e)
        {
            Debug.LogWarning("Could not ask whether other audio is playing: " + e.Message);
            return false;
        }
    }
#else
    public static bool? IsPlaying(bool ourAudioSounding) => false;
#endif
}
}
