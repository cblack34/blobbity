namespace Blobbity.Player.Tests
{

using System.Collections.Generic;
using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;

// The haptics: which tap each moment makes, that the switch silences it, and that the switch is saved.
public class HapticsPlayModeTests : TableSessionFixture
{
    private static readonly SeatId SeatOne = new SeatId("1");

    private readonly List<HapticStrength> _fired = new List<HapticStrength>();

    protected override bool RecapsPlayInstantly => false;

    [SetUp]
    public void WatchTheDevice()
    {
        _fired.Clear();
        Haptics.Device = _fired.Add;
    }

    protected override void TableCreated(GameObject root) => root.AddComponent<HapticsPlayer>();

    [Test]
    public void EachKindOfRecapItem_HasItsTap_AndAClaimingRunTapsOnceAtItsFirst()
    {
        var cells = new OccupiedCell[0];
        var card = new BlobbityCard(new BlobbityId("m"), BlobbityPattern.Row, OrdinaryCatalog.Purple);
        var tile = new TileId("t");

        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapPlaced(SeatOne, tile, 0, 0, 0, cells, false) }, 0), Is.EqualTo(HapticStrength.Light));
        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapPlaced(SeatOne, tile, 0, 0, 0, cells, true) }, 0), Is.EqualTo(HapticStrength.Light));
        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapRotated(SeatOne, 0, 0, 1, cells) }, 0), Is.EqualTo(HapticStrength.Light));
        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapBounced(SeatOne, 0, 0, cells, cells) }, 0), Is.EqualTo(HapticStrength.Light));
        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapClaimed(SeatOne, card) }, 0), Is.EqualTo(HapticStrength.Strong));
        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapWon(SeatOne, 4) }, 0), Is.EqualTo(HapticStrength.Strong));
        Assert.That(HapticsPlayer.StrengthFor(new RecapItem[] { new RecapReshuffled(SeatOne) }, 0), Is.Null);

        var claims = new RecapItem[] { new RecapClaimed(SeatOne, card), new RecapClaimed(SeatOne, card) };
        Assert.That(Enumerable.Range(0, 2).Select(i => HapticsPlayer.StrengthFor(claims, i)), Is.EqualTo(new HapticStrength?[] { HapticStrength.Strong, null }));
    }

    [Test]
    public void APlacement_TapsLight()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);

        table.Place(spot.TileX, spot.TileY);

        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }));
    }

    [Test]
    public void APlacement_TapsAgain_ForTheNextPlayerWhoSeesItReplayed()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);

        table.Place(spot.TileX, spot.TileY);
        SkipTheWholeRecap();
        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }), "finishing the recap adds nothing");

        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light, HapticStrength.Light }), "the next player is shown the move too, once");
    }

    [Test]
    public void AStack_TapsLight()
    {
        var table = BeginHumanTable(StackSetup());
        SkipTheWholeRecap();
        _fired.Clear();

        table.Place(0, 0);

        Assert.That(table.Snapshot.Recap.OfType<RecapPlaced>().Single().Covered, Is.True);
        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }));
    }

    [Test]
    public void TurningTheDrawnTile_TapsLight_OnlyWhenTheTurnChanges()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();

        table.SetQuarterTurns(1);
        table.SetQuarterTurns(1);

        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }));
    }

    [Test]
    public void TurningABoardTile_ForTheRotatePower_TapsLightOnEachTap()
    {
        BeginHumanTable(RotateSetup());
        SkipTheWholeRecap();
        LiveButton("Target0_0").onClick.Invoke();
        Assert.That(_fired, Is.Empty, "selecting the tile is silent");

        LiveButton("Turn").onClick.Invoke();
        LiveButton("Turn").onClick.Invoke();

        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light, HapticStrength.Light }));
    }

    [Test]
    public void TheRotatePower_TapsLight()
    {
        var table = BeginHumanTable(RotateSetup());
        SkipTheWholeRecap();
        var target = table.Snapshot.LegalTargets.Single(power => power.Power.Equals(OrdinaryCatalog.Rotate)).Targets.Single();

        table.Submit(new UseRotate(target.TileX, target.TileY, 1));

        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }));
    }

    [Test]
    public void TheBouncePower_TapsLight()
    {
        var table = BeginHumanTable(BounceBoardSetup());
        SkipTheWholeRecap();
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);
        table.Place(spot.TileX, spot.TileY);
        SkipTheWholeRecap();
        table.ConfirmIncomingSeat();
        SkipTheWholeRecap();
        _fired.Clear();
        var target = table.Snapshot.LegalTargets.Single(power => power.Power.Equals(OrdinaryCatalog.Bounce)).Targets.First();

        table.Submit(new UseBounce(target.TileX, target.TileY));

        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }));
    }

    [Test]
    public void AClaim_TapsStrongAfterItsPlacement_AndSeveralClaimsTapOnce()
    {
        var table = BeginHumanTable(PurpleRowSetup());
        SkipTheWholeRecap();
        _fired.Clear();

        table.Place(1, 0);

        Assert.That(table.Snapshot.Recap.OfType<RecapClaimed>().Count(), Is.EqualTo(2));
        SkipTheWholeRecap();
        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light, HapticStrength.Strong }));
    }

    [Test]
    public void TheWin_TapsStrong_InPlaceOfTheClaim()
    {
        BeginFinishedGame(TableStart.PassAndPlayDraft());
        SkipTheWholeRecap();

        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light, HapticStrength.Strong }));
    }

    [Test]
    public void WithHapticsOff_NothingTaps_AndSoundsMutedDoesNotSilenceThem()
    {
        var table = BeginHumanTable(SetupWith(BlankTile("lid")));
        SkipTheWholeRecap();
        _fired.Clear();

        SoundSettings.SfxMuted = true;
        table.SetQuarterTurns(1);
        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }), "the sound's mute is not the haptics switch");

        _fired.Clear();
        Haptics.On = false;
        table.SetQuarterTurns(2);
        var spot = table.Snapshot.LegalPlacements.First(slot => slot.Kind == PlacementKind.Beside);
        table.Place(spot.TileX, spot.TileY);
        SkipTheWholeRecap();
        Assert.That(_fired, Is.Empty);
    }

    [Test]
    public void TheSwitch_IsOnByDefault_AndSavedWhenChanged()
    {
        Assert.That(Haptics.On, Is.True);

        Haptics.On = false;
        Assert.That(PlayerPrefs.GetInt("haptics.on", 1), Is.EqualTo(0), "written to the saved settings, as a new launch reads it");
        Assert.That(Haptics.On, Is.False);

        Haptics.Reset();
        Assert.That(Haptics.On, Is.True);
    }

    [Test]
    public void TheSettingsPanel_ShowsTheSwitch_ChangesItAtOnce_AndTapsWhenItComesOn()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();
        Assert.That(ButtonFace("HapticsOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("HapticsOff"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(FindText("HapticsLabel", LiveRect("SoundPanel")).text, Is.EqualTo("Haptics"));

        LiveButton("HapticsOn").onClick.Invoke();
        Assert.That(_fired, Is.Empty, "tapping what is already chosen does nothing");

        LiveButton("HapticsOff").onClick.Invoke();
        Assert.That(Haptics.On, Is.False);
        Assert.That(ButtonFace("HapticsOff"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("HapticsOn"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(_fired, Is.Empty, "turning it off does not tap");

        LiveButton("HapticsOn").onClick.Invoke();
        Assert.That(Haptics.On, Is.True);
        Assert.That(_fired, Is.EqualTo(new[] { HapticStrength.Light }), "turning it on is felt");

        LiveButton("SoundDone").onClick.Invoke();
        LiveButton("Sound").onClick.Invoke();
        LiveButton("HapticsOff").onClick.Invoke();
        LiveButton("SoundDone").onClick.Invoke();
        LiveButton("Sound").onClick.Invoke();
        Assert.That(ButtonFace("HapticsOff"), Is.EqualTo(SplatPalette.Ink), "the panel opens on the saved switch");
    }
}
}
