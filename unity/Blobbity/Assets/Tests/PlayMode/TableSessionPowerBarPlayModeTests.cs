namespace Blobbity.Player.Tests
{

using System.Collections;
using System.Linq;
using Blobbity.App;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// The power bar in the turn tray lights the drawn tile's unused power and dims the rest. It is display only.
public class TableSessionPowerBarPlayModeTests : TableSessionFixture
{
    private static readonly SymbolId[] Powers = { OrdinaryCatalog.Rotate, OrdinaryCatalog.Stack, OrdinaryCatalog.Bounce };

    private string[] LitPowers() => Powers.Where(IsLit).Select(power => power.Value).ToArray();

    [Test]
    public void TheDrawnTilesPower_IsLit_AndTheOthersAreDimmed()
    {
        BeginHumanTable(RotateSetup());
        Assert.That(LitPowers(), Is.EqualTo(new[] { "rotate" }));
        var face = LiveRect(PowerBar.SlotPrefix + "rotate").GetComponentsInChildren<Image>(false).Single(image => image.name == "Face");
        Assert.That(face.color, Is.EqualTo(SplatPalette.RotateBadge));
    }

    [Test]
    public void AStackTile_LightsStack()
    {
        BeginHumanTable(StackSetup());
        Assert.That(LitPowers(), Is.EqualTo(new[] { "stack" }));
    }

    [Test]
    public void ABounceTile_LightsBounce()
    {
        BeginHumanTable(BounceSetup());
        Assert.That(LitPowers(), Is.EqualTo(new[] { "bounce" }));
    }

    [Test]
    public void ATileWithNoPower_LeavesAllThreeDimmed()
    {
        BeginHumanTable(SetupFrom(BlankTile("start"), BlankTile("one"), BlankTile("two")));
        Assert.That(LiveRect(PowerBar.SlotPrefix + "rotate"), Is.Not.Null);
        Assert.That(LiveRect(PowerBar.SlotPrefix + "stack"), Is.Not.Null);
        Assert.That(LiveRect(PowerBar.SlotPrefix + "bounce"), Is.Not.Null);
        Assert.That(LitPowers(), Is.Empty);
    }

    [Test]
    public void UsingTheRotate_DimsIt()
    {
        BeginHumanTable(RotateSetup());
        Assert.That(LitPowers(), Is.EqualTo(new[] { "rotate" }));

        LiveButton("Target0_0").onClick.Invoke();
        LiveButton("Turn").onClick.Invoke();
        LiveButton("RotateConfirm").onClick.Invoke();

        Assert.That(LitPowers(), Is.Empty);
    }

    [Test]
    public void UsingTheBounce_DimsIt()
    {
        BeginHumanTable(BounceBoardSetup());
        PlaceAt(LiveButton("Highlight1_0"));
        _root.GetComponent<TableSession>().ConfirmIncomingSeat();
        Assert.That(LitPowers(), Is.EqualTo(new[] { "bounce" }));

        LiveButton("Target1_0").onClick.Invoke();
        LiveButton("Bounce").onClick.Invoke();

        Assert.That(LitPowers(), Is.Empty);
    }

    [Test]
    public void PlacingTheTile_DimsItsPower()
    {
        var table = BeginHumanTable(BounceSetup());
        Assert.That(LitPowers(), Is.EqualTo(new[] { "bounce" }));

        PlaceLowest(table);

        Assert.That(LitPowers(), Is.Empty, "the next tile has no power");
    }

    [Test]
    public void ATilePlacedWithAPower_ShowsNoBadge_AndNeitherDoesThePreview()
    {
        var table = BeginHumanTable(BounceSetup());
        Assert.That(BadgesOffTheBar(), Is.Zero, "the drawn tile");
        var spot = table.Snapshot.LegalPlacements.First();

        LiveButton("Highlight" + spot.TileX + "_" + spot.TileY).onClick.Invoke();
        Assert.That(LiveRect("Preview"), Is.Not.Null);
        Assert.That(BadgesOffTheBar(), Is.Zero, "the previewed tile");

        LiveButton("Place").onClick.Invoke();
        Assert.That(table.Snapshot.View.Board.Tiles.Count, Is.EqualTo(2));
        Assert.That(BadgesOffTheBar(), Is.Zero, "the placed tile");
    }

    [Test]
    public void TappingTheBar_DoesNothing()
    {
        BeginHumanTable(RotateSetup());
        var before = FindText("Status").text;

        Assert.That(_root.GetComponentsInChildren<Button>(false).Count(button => IsUnder(button.transform, "Powers")), Is.Zero);
        Assert.That(_root.GetComponentsInChildren<Graphic>(false).Where(graphic => IsUnder(graphic.transform, "Powers")).All(graphic => !graphic.raycastTarget));
        Assert.That(FindText("Status").text, Is.EqualTo(before));
    }

    [Test]
    public void TheTutorial_ShowsTheBar()
    {
        var table = NewTable();
        table.BeginTutorial();
        table.ConfirmIncomingSeat();

        foreach (var power in Powers)
        {
            Assert.That(LiveRect(PowerBar.SlotPrefix + power.Value), Is.Not.Null, power.Value);
        }
    }

    [Test]
    public void EachSlotReportsWhereItIs_ForASplashToLandOn()
    {
        var root = new GameObject("Bar", typeof(Canvas), typeof(CanvasScaler));
        try
        {
            var area = Ui.Rect("Area", root.transform);
            area.sizeDelta = new Vector2(300f, 100f);
            var bar = new PowerBar(area);

            var spots = Powers.Select(bar.SpotOf).ToArray();

            Assert.That(spots.Select(spot => spot.Power), Is.EqualTo(Powers));
            Assert.That(spots.All(spot => spot.Min.x < spot.Max.x && spot.Min.y < spot.Max.y));
            Assert.That(spots[0].Max.x, Is.LessThanOrEqualTo(spots[1].Min.x));
            Assert.That(spots[1].Max.x, Is.LessThanOrEqualTo(spots[2].Min.x));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public IEnumerator TheBarFitsTheTray_OnThePhone() => BarFitsTheTray(1080, 2340);

    [UnityTest]
    public IEnumerator TheBarFitsTheTray_OnA4By3Ipad() => BarFitsTheTray(1536, 2048);

    private IEnumerator BarFitsTheTray(int width, int height)
    {
        BeginHumanTable(RotateSetup());
        var target = new RenderTexture(width, height, 24);
        var camera = new GameObject("Camera").AddComponent<Camera>();
        try
        {
            camera.targetTexture = target;
            var canvas = _root.GetComponentInChildren<Canvas>(true);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;

            var turn = LiveRect("Turn");
            var neighbours = new[] { "Pending", "Spin", "Secrets" }.Select(name => Local(turn, LiveRect(name))).ToArray();
            var inside = Local(turn, turn);
            foreach (var power in Powers)
            {
                var badge = Local(turn, LiveRect(PowerBar.SlotPrefix + power.Value).Find(PowerBar.BadgeName));
                Assert.That(badge.width, Is.GreaterThanOrEqualTo(60f), power.Value + " stays legible");
                Assert.That(Mathf.Abs(badge.width - badge.height), Is.LessThan(1f), power.Value + " is round");
                Assert.That(badge.xMin >= inside.xMin && badge.xMax <= inside.xMax && badge.yMin >= inside.yMin && badge.yMax <= inside.yMax, power.Value + " is inside the tray");
                Assert.That(neighbours.Any(other => other.Overlaps(badge)), Is.False, power.Value + " clears the tile, Spin and the secret blobbities");
            }
        }
        finally
        {
            Object.DestroyImmediate(camera.gameObject);
            target.Release();
        }
    }

    // rect's bounds in turn's own units.
    private static Rect Local(RectTransform turn, Transform rect)
    {
        var corners = new Vector3[4];
        ((RectTransform)rect).GetWorldCorners(corners);
        var min = turn.InverseTransformPoint(corners[0]);
        var max = turn.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
}
