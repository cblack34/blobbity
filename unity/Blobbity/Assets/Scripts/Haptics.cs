namespace Blobbity.Player
{

using System;
using UnityEngine;

// The values are what Plugins/iOS/Haptics.mm reads.
internal enum HapticStrength
{
    Light = 0,
    Strong = 1,
    Win = 2,
}

// The player's haptics switch, saved across launches and on until turned off, and the one place a tap on the phone is asked for. The settings
// panel sets the switch; HapticsPlayer fires the taps.
internal static class Haptics
{
    private const string OnKey = "haptics.on";

    // What a tap does on the device. Tests swap it to see what fired without hardware.
    internal static Action<HapticStrength> Device = HapticsDevice.Fire;

    public static bool On
    {
        get => PlayerPrefs.GetInt(OnKey, 1) != 0;
        set
        {
            PlayerPrefs.SetInt(OnKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void Fire(HapticStrength strength)
    {
        if (On)
        {
            Device(strength);
        }
    }

    // Forgets the saved switch and the swapped device; tests use it to leave nothing behind.
    internal static void Reset()
    {
        PlayerPrefs.DeleteKey(OnKey);
        Device = HapticsDevice.Fire;
    }
}
}
