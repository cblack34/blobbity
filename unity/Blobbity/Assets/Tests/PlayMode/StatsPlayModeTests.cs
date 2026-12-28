namespace Blobbity.Player.Tests
{

using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class StatsPlayModeTests : TableSessionFixture
{
    private static readonly TableStart HumansOnly = new(2, new[] { false, false }, 0, true);
    private static readonly TableStart VsComputer = new(2, new[] { false, true }, 0, true);

    [Test]
    public void WinningAgainstTheComputer_CountsPlayedAndBeatTheComputer()
    {
        var table = BeginFinishedGame(VsComputer);

        Assert.That(table.Stats, Is.EqualTo(new GameStats(1, 1, 0)));
    }

    [Test]
    public void APassAndPlayGame_CountsPlayedAndPassAndPlay()
    {
        var table = BeginFinishedGame(HumansOnly);

        Assert.That(table.Stats, Is.EqualTo(new GameStats(1, 0, 1)));
    }

    [Test]
    public void TheComputerWinning_CountsPlayedOnly()
    {
        var purple = Cell.Color(OrdinaryCatalog.Purple);
        var table = NewTable();
        table.Begin(VsComputer, OneClaimSetup(VsComputer,
            new Tile(new TileId("start"), purple, purple, purple, purple),
            BlankTile("human"),
            new Tile(new TileId("computer"), purple, purple, purple, purple),
            BlankTile("pad")));
        table.ConfirmIncomingSeat();
        PlaceRightmost(table);

        Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), table.Snapshot.Status.Message);
        Assert.That(table.Snapshot.Status.Seat.Value.Value, Is.EqualTo("2"));
        Assert.That(table.Stats, Is.EqualTo(new GameStats(1, 0, 0)));
    }

    [Test]
    public void ATableOfComputersThatEndsWhileStarting_StillCounts()
    {
        var computers = new TableStart(2, new[] { true, true }, 0, true);
        var purple = Cell.Color(OrdinaryCatalog.Purple);
        var table = NewTable();

        table.Begin(computers, OneClaimSetup(computers, new Tile(new TileId("start"), purple, purple, purple, purple), new Tile(new TileId("next"), purple, purple, purple, purple), BlankTile("pad")));

        Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), table.Snapshot.Status.Message);
        Assert.That(table.Stats, Is.EqualTo(new GameStats(1, 0, 0)));
    }

    [Test]
    public void AGameCountsOnce_HoweverManyInputsFollowItsWin()
    {
        var table = BeginFinishedGame(HumansOnly);

        table.ConfirmIncomingSeat();
        table.SetQuarterTurns(1);
        table.NewSetup();

        Assert.That(table.Stats.Played, Is.EqualTo(1));
    }

    [Test]
    public void QuittingOrLeavingAGame_DoesNotCountIt()
    {
        var table = NewTable();
        table.Begin(HumansOnly);
        PlaceRightmost(table);
        table.NewSetup();
        Assert.That(table.Stats.IsEmpty, Is.True, "quit");

        table.Begin(HumansOnly);
        PlaceRightmost(table);
        table = Relaunch();
        LiveButton("Resume").onClick.Invoke();
        Assert.That(table.Stats.IsEmpty, Is.True, "left unfinished, then resumed");
    }

    [Test]
    public void TheLine_IsHiddenWhileEveryCountIsZero_AndShowsTheThreeNumbersAfterAGame()
    {
        NewTable();
        Assert.That(LiveRect("Stats"), Is.Null);
        Object.DestroyImmediate(_root);

        BeginFinishedGame(VsComputer).NewSetup();

        var line = LiveRect("Stats").GetComponent<Text>().text;
        Assert.That(line, Is.EqualTo(Lang.Get("setup.stats", ("played", 1), ("computer", 1), ("passAndPlay", 0))));
        Assert.That(line, Does.Not.Contain("{"));
    }

    [Test]
    public void TheStats_AreKeptForTheNextLaunch()
    {
        BeginFinishedGame(VsComputer);
        Object.DestroyImmediate(_root);
        BeginFinishedGame(HumansOnly);

        var table = Relaunch();

        Assert.That(table.Stats, Is.EqualTo(new GameStats(2, 1, 1)));
        Assert.That(LiveRect("Stats"), Is.Not.Null, "setup shows them");
    }

    [Test]
    public void ADamagedStatsFile_StartsFromZero()
    {
        DeviceFile.Write(TableSession.StatsFile, "nonsense");

        var table = NewTable();

        Assert.That(table.Stats.IsEmpty, Is.True);
        Assert.That(LiveRect("Stats"), Is.Null);
    }

    private TableSession Relaunch()
    {
        Object.DestroyImmediate(_root);
        return NewTable();
    }
}
}
