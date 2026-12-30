namespace Blobbity.Player
{

using System.Collections.Generic;
using Blobbity.App;
using UnityEngine;

// Taps the phone at the moments SfxPlayer sounds a move: a light one for a place, spin, stack or bounce, and a stronger one for a claim, and a three-knock drum-roll for the win.
// The sound's own mute does not silence it; the haptics switch does.
[RequireComponent(typeof(TableSession))]
public sealed class HapticsPlayer : MonoBehaviour
{
    // The tap for an item of a recap, null for none; the same items sound, so a run of claims taps once.
    internal static HapticStrength? StrengthFor(IReadOnlyList<RecapItem> items, int index)
    {
        switch (SfxPlayer.NameFor(items, index))
        {
            case null:
                return null;
            case SfxPlayer.ClaimSound:
                return HapticStrength.Strong;
            case SfxPlayer.WinSound:
                return HapticStrength.Win;
            default:
                return HapticStrength.Light;
        }
    }

    private void Awake()
    {
        var session = GetComponent<TableSession>();
        session.QuarterTurnsChanged += () => Haptics.Fire(HapticStrength.Light);
        session.PowerTurned += () => Haptics.Fire(HapticStrength.Light);
        session.RecapItemStarted += (items, index) =>
        {
            var strength = StrengthFor(items, index);
            if (strength.HasValue)
            {
                Haptics.Fire(strength.Value);
            }
        };
    }
}
}
