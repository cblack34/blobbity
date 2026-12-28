namespace Blobbity.Player.Tests
{

using Blobbity.App;
using Blobbity.Player;
using NUnit.Framework;
using UnityEngine;

public class SavedGamePlayModeTests : TableSessionFixture
{
    private static TableStart TwoHumans() => new TableStart(2, new[] { false, false }, 0, true);

    [Test]
    public void AGameInProgress_IsOfferedAtTheNextLaunch_AndResumeReopensItAtTheSameSeatAndStep()
    {
        var table = NewTable();
        Assert.That(FindButton("Resume").gameObject.activeInHierarchy, Is.False, "nothing saved, so no choice");
        table.Begin(TwoHumans());
        PlaceRightmost(table);
        var before = Describe(table.Snapshot);

        table = Relaunch();
        Assert.That(LiveButton("Resume"), Is.Not.Null, "the choice is offered");
        Assert.That(LiveButton("NewGame"), Is.Not.Null);
        Assert.That(table.IsStarted, Is.False, "nothing resumes until the player chooses");

        LiveButton("Resume").onClick.Invoke();
        Assert.That(table.IsStarted, Is.True);
        Assert.That(Describe(table.Snapshot), Is.EqualTo(before));
        Assert.That(LiveButton("Resume"), Is.Null, "the choice closes");
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Not.Null, "the resumed game stays saved");
    }

    [Test]
    public void NewGame_DropsTheSave_AndOpensSetupWithItsSeats()
    {
        var table = NewTable();
        table.Begin(new TableStart(3, new[] { false, true, false }, 0, true));
        PlaceRightmost(table);

        table = Relaunch();
        LiveButton("NewGame").onClick.Invoke();

        Assert.That(table.IsStarted, Is.False);
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Null);
        AssertSetupShows(3, new[] { false, true, false });
        Assert.That(LiveButton("Resume"), Is.Null);
    }

    [Test]
    public void Quitting_ALesson_OrAGivenDeal_LeaveNothingToResume()
    {
        var table = NewTable();
        table.Begin(TwoHumans());
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Not.Null, "a new game is saved from its deal");
        table.NewSetup();
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Null, "quit");

        table.Begin(TwoHumans());
        table.BeginTutorial();
        table.ConfirmIncomingSeat();
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Null, "a lesson restarts rather than resumes");

        table.Begin(TwoHumans());
        table.Begin(TableStart.PassAndPlayDraft(), SetupWith(BlankTile("lid")));
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Null, "any new game drops the last one's save");

        Relaunch();
        Assert.That(LiveButton("Resume"), Is.Null);
    }

    [Test]
    public void ADamagedSave_IsDropped_AndSetupShows()
    {
        DeviceFile.Write(TableSession.SaveFile, "blobbity-save 0\nnonsense");
        NewTable();

        Assert.That(LiveButton("Resume"), Is.Null);
        Assert.That(LiveButton("Start"), Is.Not.Null);
        Assert.That(DeviceFile.Read(TableSession.SaveFile), Is.Null);
    }

    // The app closing and opening again: a fresh session reads whatever the last one saved.
    private TableSession Relaunch()
    {
        Object.DestroyImmediate(_root);
        return NewTable();
    }

    private static string Describe(TableSnapshot snapshot) =>
        snapshot.View.CurrentSeat + "|" + snapshot.Status.Kind + "|" + snapshot.ConcealVisible + "|" + snapshot.View.PendingMatchTile?.Id + "|" + CellsOf(snapshot.View);
}
}
