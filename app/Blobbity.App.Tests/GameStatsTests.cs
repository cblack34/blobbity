namespace Blobbity.App.Tests;

using Blobbity.App;

public class GameStatsTests
{
    private static readonly TableStart PassAndPlay = new(3, new[] { false, false, false }, 0, true);
    private static readonly TableStart VsComputer = new(3, new[] { false, true, false }, 0, true);
    private static readonly TableStart ComputersOnly = new(2, new[] { true, true }, 0, true);

    private static TableStatus Won(int seatIndex, TableStart start) => TableStatus.Won(start.SeatAt(seatIndex));

    [Test]
    public void AHumanWinningAgainstTheComputer_CountsAsPlayedAndWonAgainstTheComputer()
    {
        var stats = GameStats.None.AfterGame(VsComputer, Won(2, VsComputer));

        Assert.That(stats, Is.EqualTo(new GameStats(1, 1, 0)));
    }

    [Test]
    public void TheComputerWinning_CountsAsPlayedOnly()
    {
        Assert.That(GameStats.None.AfterGame(VsComputer, Won(1, VsComputer)), Is.EqualTo(new GameStats(1, 0, 0)));
        Assert.That(GameStats.None.AfterGame(ComputersOnly, Won(0, ComputersOnly)), Is.EqualTo(new GameStats(1, 0, 0)));
    }

    [Test]
    public void AFinishedGameOfAllHumans_CountsAsPlayedAndPassAndPlay()
    {
        Assert.That(GameStats.None.AfterGame(PassAndPlay, Won(1, PassAndPlay)), Is.EqualTo(new GameStats(1, 0, 1)));
    }

    [Test]
    public void AGameThatIsNotWon_CountsForNothing()
    {
        foreach (var status in new[] { TableStatus.ToAct(VsComputer.SeatAt(0)), TableStatus.ToConfirm(VsComputer.SeatAt(0)), TableStatus.Ended(), TableStatus.Stopped(StopReason.OutOfTiles, "stuck") })
        {
            Assert.That(GameStats.None.AfterGame(VsComputer, status).IsEmpty, Is.True, status.Kind.ToString());
        }
    }

    [Test]
    public void Games_AddUp()
    {
        var stats = GameStats.None
            .AfterGame(VsComputer, Won(0, VsComputer))
            .AfterGame(VsComputer, Won(1, VsComputer))
            .AfterGame(PassAndPlay, Won(0, PassAndPlay));

        Assert.That(stats, Is.EqualTo(new GameStats(3, 1, 1)));
    }

    [Test]
    public void WrittenStats_ReadBackTheSame()
    {
        var stats = new GameStats(12, 5, 3);

        Assert.That(GameStats.Read(stats.Write()), Is.EqualTo(stats));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("nonsense")]
    [TestCase("blobbity-stats 2\n1\n1\n1")]
    [TestCase("blobbity-stats 1\n1\nx\n1")]
    [TestCase("blobbity-stats 1\n1\n-1\n1")]
    [TestCase("blobbity-stats 1\n1\n1")]
    [TestCase("blobbity-stats 1\n0\n1\n0")]
    [TestCase("blobbity-stats 1\n2\n1\n2")]
    [TestCase("blobbity-stats 1\n5\n2147483647\n2147483647")]
    public void AnythingElse_ReadsAsNoGamesPlayed(string? text)
    {
        Assert.That(GameStats.Read(text), Is.EqualTo(GameStats.None));
    }
}
