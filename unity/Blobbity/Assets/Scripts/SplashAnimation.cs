namespace Blobbity.Player
{

using System;
using Blobbity.Rules;
using UnityEngine;

// The picture and the pace of a power splash: the badge pops up from its cell on the drawn tile, spins out to the middle of the table,
// then shrinks into the power's slot on the power bar, over a soft dim.
internal sealed class SplashAnimation
{
    private const float Seconds = 1f;

    // How much bigger than its start size the badge grows, and how far it turns on the way (a whole number of turns, so it ends upright).
    internal const float PeakScale = 3.5f;
    private const float SpinDegrees = 360f;
    private const float DimAlpha = 0.35f;

    // The badge starts this share of its cell in from each edge.
    private const float StartInset = 0.16f;

    // The badge is out for the first half and on its way to the bar for the second.
    private const float OutShare = 0.5f;

    private readonly RecapStage _stage;
    private readonly Func<SymbolId, PowerSpot> _barSpotOf;

    // barSpotOf says where a power's slot on the power bar is, when the splash starts.
    public SplashAnimation(RecapStage stage, Func<SymbolId, PowerSpot> barSpotOf)
    {
        _stage = stage;
        _barSpotOf = barSpotOf;
    }

    // What the heading says while it plays.
    public static string Caption(SymbolId power) => Lang.Get("splash.caption", ("power", Lang.Get("power." + power.Value)));

    // The picture for one power, which the stage must already be open for.
    public RecapStep Begin(PowerSpot spot)
    {
        var screen = _stage.ScreenLayer;
        var dim = Ui.Image("SplashDim", screen, SplatPalette.Overlay);
        Ui.Stretch(dim.rectTransform);
        var cell = _stage.ScreenSpan(spot.Min, spot.Max);
        var from = (cell.Centre, Size: cell.Size * (1f - (2f * StartInset)));
        var slot = _barSpotOf(spot.Power);
        var to = _stage.ScreenSpan(slot.Min, slot.Max);
        var badge = Ui.Centered("SplashBadge", screen, new Vector2(from.Size, from.Size));
        PowerBadge.Paint(badge, spot.Power);
        var centre = Vector2.zero;
        return new RecapStep(Seconds, progress =>
        {
            var away = progress < OutShare ? progress / OutShare : (1f - progress) / (1f - OutShare);
            var eased = Mathf.SmoothStep(0f, 1f, away);
            var (rest, restScale) = progress < OutShare ? (from.Centre, 1f) : (to.Centre, to.Size / from.Size);
            badge.anchoredPosition = Vector2.Lerp(rest, centre, eased);
            badge.localScale = Vector3.one * Mathf.Lerp(restScale, PeakScale, eased);
            badge.localRotation = Quaternion.Euler(0f, 0f, -SpinDegrees * Mathf.SmoothStep(0f, 1f, progress));
            dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, DimAlpha * eased);
        });
    }
}
}
