namespace Blobbity.Player.Tests
{

using Blobbity.App;
using Blobbity.Player;
using NUnit.Framework;

public class ComputerLevelPlayModeTests : TableSessionFixture
{
    private TableStart _started;

    private void StartFromSetup()
    {
        _started = null;
        _root.GetComponent<TableView>().SetupView.Started += draft => _started ??= draft;
        LiveButton("Start").onClick.Invoke();
    }

    [Test]
    public void Setup_OffersTheLevel_OnlyWhileASeatIsTheComputer()
    {
        NewTable();
        Assert.That(LiveButton("LevelEasy"), Is.Null, "two humans have no computer to level");

        LiveButton("Ai1").onClick.Invoke();

        Assert.That(ButtonFace("LevelNormal"), Is.EqualTo(SplatPalette.Ink), "Normal is the default");
        Assert.That(ButtonFace("LevelEasy"), Is.Not.EqualTo(SplatPalette.Ink));

        LiveButton("Human1").onClick.Invoke();

        Assert.That(LiveButton("LevelEasy"), Is.Null);
    }

    [Test]
    public void ChoosingEasy_StartsTheGameEasy_AndSetupComesBackWithIt()
    {
        var table = NewTable();
        LiveButton("Ai1").onClick.Invoke();

        LiveButton("LevelEasy").onClick.Invoke();
        StartFromSetup();

        Assert.That(_started.Level, Is.EqualTo(ComputerLevel.Easy));
        Assert.That(table.CurrentStart.Level, Is.EqualTo(ComputerLevel.Easy));
        Assert.That(ComputerLevelSettings.Level, Is.EqualTo(ComputerLevel.Easy));

        table.NewSetup();

        Assert.That(ButtonFace("LevelEasy"), Is.EqualTo(SplatPalette.Ink));
    }

    [Test]
    public void TheChosenLevel_IsSavedForTheNextLaunch()
    {
        NewTable();
        LiveButton("Ai1").onClick.Invoke();
        LiveButton("LevelEasy").onClick.Invoke();
        UnityEngine.Object.Destroy(_root);

        ComputerLevelSettings.Reload();
        NewTable();
        LiveButton("Ai1").onClick.Invoke();

        Assert.That(ButtonFace("LevelEasy"), Is.EqualTo(SplatPalette.Ink));
    }

    [Test]
    public void PlayAgain_UsesTheSavedLevel_EvenAfterAGameThatBeganAtAnother()
    {
        ComputerLevelSettings.Level = ComputerLevel.Easy;
        var table = BeginFinishedGame(TableStart.HumanThenAi());

        LiveButton("PlayAgain").onClick.Invoke();

        Assert.That(table.CurrentStart.Level, Is.EqualTo(ComputerLevel.Easy));
    }
}
}
