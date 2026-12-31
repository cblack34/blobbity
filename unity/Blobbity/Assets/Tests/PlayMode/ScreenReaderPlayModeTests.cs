namespace Blobbity.Player.Tests
{

using System.Linq;
using Blobbity.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UI;

public class ScreenReaderPlayModeTests : TableSessionFixture
{
    [SetUp]
    public void TurnScreenReaderOn() => AssistiveSupport.screenReaderStatusOverride = AssistiveSupport.ScreenReaderStatusOverride.ForceEnabled;

    [TearDown]
    public void TurnScreenReaderBackToTheDevice() => AssistiveSupport.screenReaderStatusOverride = AssistiveSupport.ScreenReaderStatusOverride.OSDriven;

    private AccessibilityNode[] Read()
    {
        var tree = _root.GetComponent<TableView>().ScreenReader;
        tree.Refresh();
        return tree.Hierarchy.rootNodes.ToArray();
    }

    private static AccessibilityNode Node(AccessibilityNode[] nodes, string label) =>
        nodes.FirstOrDefault(node => node.label == label);

    private void AssertEveryButtonIsRead(AccessibilityNode[] nodes)
    {
        var buttons = _root.GetComponentsInChildren<Button>(false).Count(button => button.name != "Dim");
        Assert.That(nodes.Count(node => node.role == AccessibilityRole.Button), Is.EqualTo(buttons), "a button on screen has no words for the screen reader");
    }

    [Test]
    public void SetupButtonsAndChoices_AreReadWithWhichIsChosen()
    {
        NewTable();

        var nodes = Read();

        foreach (var label in new[] { "Start", "Rules", "Learn to play", "Sound" })
        {
            Assert.That(Node(nodes, label)?.role, Is.EqualTo(AccessibilityRole.Button), label);
        }

        Assert.That(Node(nodes, "Seats")?.role, Is.EqualTo(AccessibilityRole.StaticText));
        Assert.That(Node(nodes, "2").state, Is.EqualTo(AccessibilityState.Selected), "the chosen seat count");
        Assert.That(Node(nodes, "3").state, Is.EqualTo(AccessibilityState.None));
        Assert.That(Node(nodes, "Start").frame.width, Is.GreaterThan(0f));
        AssertEveryButtonIsRead(nodes);
    }

    [Test]
    public void ATurn_ReadsSeatsTilesSpotsAndBlobbityCards()
    {
        BeginHumanTable(RotateSetup());

        var nodes = Read();
        var labels = nodes.Select(node => node.label).ToArray();

        Assert.That(Node(nodes, "Seat 1, 0 of 4 claims")?.state, Is.EqualTo(AccessibilityState.Selected), "the seat in play");
        Assert.That(Node(nodes, "Seat 2, 0 of 4 claims")?.state, Is.EqualTo(AccessibilityState.None));
        Assert.That(labels, Has.Some.StartsWith("Tile at column 0, row 0: top left"), "a board tile");
        Assert.That(labels, Has.Some.StartsWith("Your tile: top left"), "the drawn tile");
        Assert.That(labels, Has.Some.StartsWith("Empty spot at column"), "a place to put it");
        Assert.That(labels.Count(label => label == "Blobbity card, a row in purple"), Is.EqualTo(2), "the seat's secret blobbities");
        Assert.That(labels, Has.Member("Spin"));
        AssertEveryButtonIsRead(nodes);
    }

    [Test]
    public void AModalScreen_HidesWhatIsBehindIt()
    {
        NewTable();

        _root.GetComponent<TableView>().Sound.ShowSetup();
        var nodes = Read();

        Assert.That(Node(nodes, "Done")?.role, Is.EqualTo(AccessibilityRole.Button));
        Assert.That(Node(nodes, "Start"), Is.Null);
    }

    [Test]
    public void AReaderTurnedOffAndOn_IsGivenTheHierarchyAgain()
    {
        NewTable();
        Read();
        var tree = _root.GetComponent<TableView>().ScreenReader;

        AssistiveSupport.activeHierarchy = null;
        tree.Refresh();

        Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(tree.Hierarchy));
    }

    [Test]
    public void WithNoScreenReader_NothingIsBuilt()
    {
        NewTable();
        AssistiveSupport.screenReaderStatusOverride = AssistiveSupport.ScreenReaderStatusOverride.ForceDisabled;

        var tree = _root.GetComponent<TableView>().ScreenReader;
        tree.Refresh();

        Assert.That(tree.Hierarchy, Is.Null);
    }
}
}
