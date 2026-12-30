namespace Blobbity.App.Tests;

using Blobbity.App;

public class RatingPromptTests
{
    [TestCase(0, false)]
    [TestCase(2, false)]
    [TestCase(3, true)]
    [TestCase(7, true)]
    public void NeverAsked_IsDueFromTheThirdFinishedGame(int played, bool due)
    {
        Assert.That(RatingPrompt.Due(played, askedAt: 0), Is.EqualTo(due));
    }

    [TestCase(3, false)]
    [TestCase(22, false)]
    [TestCase(23, true)]
    [TestCase(40, true)]
    public void AfterBeingAsked_IsNotDueAgainUntilTwentyMoreGames(int played, bool due)
    {
        Assert.That(RatingPrompt.Due(played, askedAt: 3), Is.EqualTo(due));
    }
}
