namespace Blobbity.App;

// When to ask the player for a store rating: after their third finished game, then again only after twenty more.
public static class RatingPrompt
{
    private const int FirstAskAfter = 3;
    private const int AskAgainAfter = 20;

    // askedAt is the games-played count when the player was last asked, 0 if never.
    public static bool Due(int played, int askedAt) =>
        askedAt == 0 ? played >= FirstAskAfter : played >= askedAt + AskAgainAfter;
}
