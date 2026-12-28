namespace Blobbity.Player
{

using Blobbity.App;

// Which music layers a snapshot calls for, and whether the music dips or plays out. Pure, so the player's AudioSources stay thin.
internal readonly struct MusicMix
{
    private MusicMix(bool bed, bool pulse, bool sparkle, bool dip, bool fadesOut)
    {
        Bed = bed;
        Pulse = pulse;
        Sparkle = sparkle;
        Dip = dip;
        FadesOut = fadesOut;
    }

    public bool Bed { get; }

    public bool Pulse { get; }

    public bool Sparkle { get; }

    // The pass-and-play hand-off cover, which waits for the outgoing player's recap: the music drops back to its base layer and sits lower.
    public bool Dip { get; }

    // A win: every layer plays, then the whole track fades out.
    public bool FadesOut { get; }

    // The setup and resume screens: the bed alone, at its normal level.
    public static MusicMix Setup() => Earned(false, false);

    public static MusicMix For(TableSnapshot snapshot)
    {
        switch (snapshot.Status.Kind)
        {
            case TableStatusKind.Won:
                return Finale();
            case TableStatusKind.ToConfirm when snapshot.Recap.Count == 0:
                return Handoff();
            case TableStatusKind.ToConfirm:
            case TableStatusKind.ToAct:
                var mostClaims = MostClaims(snapshot.View);
                return Earned(mostClaims >= 1, mostClaims >= snapshot.View.ClaimsRequiredToWin - 1);
            default:
                return Off();
        }
    }

    private static MusicMix Off() => new MusicMix(false, false, false, false, false);

    private static MusicMix Handoff() => new MusicMix(true, false, false, true, false);

    private static MusicMix Finale() => new MusicMix(true, true, true, false, true);

    private static MusicMix Earned(bool pulse, bool sparkle) => new MusicMix(true, pulse, sparkle, false, false);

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
