namespace Blobbity.Player.Tests
{

using Blobbity.App;
using NUnit.Framework;
using UnityEngine;

public class RatingPromptPlayModeTests : TableSessionFixture
{
    private static readonly TableStart HumansOnly = new(2, new[] { false, false }, 0, true);

    private sealed class CountingStoreReview : IStoreReview
    {
        public int Requests;

        public void Request() => Requests++;
    }

    // A game finished on a device that has already finished `before` others, then back to setup.
    private (TableSession Table, CountingStoreReview Review) FinishGameAfter(int before)
    {
        DeviceFile.Write(TableSession.StatsFile, new GameStats(before, 0, before).Write());
        var table = BeginFinishedGame(HumansOnly);
        var review = new CountingStoreReview();
        table.StoreReview = review;
        table.NewSetup();
        return (table, review);
    }

    [TestCase(0, 0)]
    [TestCase(1, 0)]
    [TestCase(2, 1)]
    public void TheThirdFinishedGame_AsksOnReturningToSetup_AndNotBefore(int before, int requests)
    {
        Assert.That(FinishGameAfter(before).Review.Requests, Is.EqualTo(requests));
    }

    [Test]
    public void AGameThatEnds_DoesNotAskUntilThePlayerIsBackOnSetup()
    {
        DeviceFile.Write(TableSession.StatsFile, new GameStats(2, 0, 2).Write());
        var review = new CountingStoreReview();
        BeginFinishedGame(HumansOnly, () => _root.GetComponent<TableSession>().StoreReview = review);

        Assert.That(review.Requests, Is.EqualTo(0));
    }

    [Test]
    public void QuittingAGame_DoesNotAsk()
    {
        DeviceFile.Write(TableSession.StatsFile, new GameStats(5, 0, 5).Write());
        var table = NewTable();
        var review = new CountingStoreReview();
        table.StoreReview = review;
        table.Begin(HumansOnly);

        table.NewSetup();

        Assert.That(review.Requests, Is.EqualTo(0));
    }

    [Test]
    public void AfterAsking_TheNextAskWaitsForTwentyMoreGames_AndTheWaitSurvivesARelaunch()
    {
        Assert.That(FinishGameAfter(2).Review.Requests, Is.EqualTo(1));

        Object.DestroyImmediate(_root);
        Assert.That(FinishGameAfter(3).Review.Requests, Is.EqualTo(0), "the next game");

        Object.DestroyImmediate(_root);
        Assert.That(FinishGameAfter(21).Review.Requests, Is.EqualTo(0), "one short of twenty more");

        Object.DestroyImmediate(_root);
        Assert.That(FinishGameAfter(22).Review.Requests, Is.EqualTo(1), "twenty more");
    }
}
}
