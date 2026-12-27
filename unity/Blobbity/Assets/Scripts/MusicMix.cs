namespace Blobbity.Player
{

using Blobbity.App;

// Which music layers a snapshot calls for, and whether the music dips or plays out. Pure, so the player's AudioSources stay thin.
internal readonly struct MusicMix
{
    private MusicMix(bool bed, bool pulse, bool sparkle, bool dip, bool finale)
    {
        Bed = bed;
        Pulse = pulse;
        Sparkle = sparkle;
        Dip = dip;
        Finale = finale;
    }

    public bool Bed { get; }

    public bool Pulse { get; }

    public bool Sparkle { get; }

    // The pass-and-play hand-off: the music drops back to its base layer and sits lower.
    public bool Dip { get; }

    // A win: every layer plays, then the whole track fades out.
    public bool Finale { get; }

    public static MusicMix For(TableSnapshot snapshot)
    {
        switch (snapshot.Status.Kind)
        {
            case TableStatusKind.Won:
                return new MusicMix(true, true, true, false, true);
            case TableStatusKind.ToConfirm:
                return new MusicMix(true, false, false, true, false);
            case TableStatusKind.ToAct:
                var mostClaims = MostClaims(snapshot.View);
                return new MusicMix(true, mostClaims >= 1, mostClaims >= snapshot.View.ClaimsRequiredToWin - 1, false, false);
            default:
                return new MusicMix(false, false, false, false, false);
        }
    }

    private static int MostClaims(SeatView view)
    {
        var most = 0;
        foreach (var seat in view.Claims)
        {
            most = System.Math.Max(most, seat.Blobbities.Count);
        }

        return most;
    }
}
}
