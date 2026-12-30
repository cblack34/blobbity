namespace Blobbity.Player.Tests
{

using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using Blobbity.Rules;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;

// What the table session tests share: a root object the session lives on, and the tools to find what it drew.
public abstract class TableSessionFixture
{
    protected GameObject _root;

    // Most tests tap and assert straight away, so a recap is over the moment it starts; the recap fixture plays them for real.
    protected virtual bool RecapsPlayInstantly => true;

    private RenderTexture _target;
    private Camera _camera;
    private InputSettings _originalSettings;
    private InputSettings _temporarySettings;
    private InputDevice _device;

    // A game left saved by one test would open the next test's table on the resume choice, and its stats would show on the next one's setup.
    [SetUp]
    public void ResetSettings()
    {
        SoundSettings.Reset();
        Haptics.Reset();
        DebugPanel.Reset();
        ComputerLevelSettings.Reset();
        RatingSettings.Reset();
        DeviceFile.Delete(TableSession.SaveFile);
        DeviceFile.Delete(TableSession.StatsFile);
    }

    [TearDown]
    public void TearDown()
    {
        ReleaseLiveInput();
        if (_root != null)
        {
            Object.DestroyImmediate(_root);
        }

        SoundSettings.Reset();
        Haptics.Reset();
        DebugPanel.Reset();
        ComputerLevelSettings.Reset();
        RatingSettings.Reset();
        DeviceFile.Delete(TableSession.SaveFile);
        DeviceFile.Delete(TableSession.StatsFile);
    }

    // The view alone, with no session: a test that renders snapshots into it by hand, to change the game under a preview without the view's Place.
    protected TableView NewViewOnly()
    {
        _root = new GameObject("Table");
        var view = _root.AddComponent<TableView>();
        view.Recap.PlaysInstantly = true;
        return view;
    }

    // An App table past its first hand-off, with the seat ready to act.
    protected static Table StartedTable(GameSetup setup)
    {
        var table = new Table(new LocalSession(), TableStart.PassAndPlayDraft(), setup);
        table.Start();
        table.Confirm();
        return table;
    }

    protected TableSession NewTable()
    {
        _root = new GameObject("Table");
        var table = _root.AddComponent<TableSession>();
        _root.GetComponent<TableView>().Recap.PlaysInstantly = RecapsPlayInstantly;
        TableCreated(_root);
        return table;
    }

    // A test's chance to add what listens to the session, before any game starts.
    protected virtual void TableCreated(GameObject root)
    {
    }


    protected sealed class CountingStoreReview : IStoreReview
    {
        public int Requests;

        public void Request() => Requests++;
    }

    // A start tile and fourteen blanks: enough for a row too long to fit.
    protected static GameSetup LongRowSetup() => SetupFrom(new[] { BlankTile("start") }.Concat(Enumerable.Range(0, 14).Select(i => BlankTile("t" + i))).ToArray());

    protected TableSession BeginLongRowTable()
    {
        var table = BeginHumanTable(LongRowSetup());
        for (var i = 0; i < 9; i++)
        {
            PlaceRightmost(table);
        }

        Canvas.ForceUpdateCanvases();
        return table;
    }

    // Runs body on a table drawn by a camera onto a 1080 x 2340 screen, so a virtual device can land on it whatever the editor's
    // game view is, with input counted though the test player is not focused. The device, camera and input settings go in the end.
    protected IEnumerator WithLiveInput<TDevice>(TableSession table, System.Func<Camera, TDevice, IEnumerator> body)
        where TDevice : InputDevice
    {
        try
        {
            _target = new RenderTexture(1080, 2340, 24);
            var camera = _camera = new GameObject("Camera").AddComponent<Camera>();
            camera.targetTexture = _target;
            camera.orthographic = true;
            var canvas = _root.GetComponentInChildren<Canvas>(true);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            canvas.GetComponent<CanvasScaler>().scaleFactor = 1f;

            _originalSettings = InputSystem.settings;
            _temporarySettings = ScriptableObject.CreateInstance<InputSettings>();
            _temporarySettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _temporarySettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _temporarySettings;
            var device = InputSystem.AddDevice<TDevice>();
            _device = device;

            // Render once to lay the table out on the new canvas, let a frame pass so layout settles, then render again to draw on the settled sizes.
            table.SetQuarterTurns(0);
            yield return null;
            Canvas.ForceUpdateCanvases();
            table.SetQuarterTurns(0);
            yield return null;
            yield return body(camera, device);
        }
        finally
        {
            ReleaseLiveInput();
        }
    }

    // Also run from TearDown: a failed assertion in a nested body ends the test without disposing the iterator that holds the finally.
    private void ReleaseLiveInput()
    {
        if (_device != null)
        {
            InputSystem.RemoveDevice(_device);
            _device = null;
        }

        if (_originalSettings != null)
        {
            InputSystem.settings = _originalSettings;
            _originalSettings = null;
        }

        if (_temporarySettings != null)
        {
            Object.DestroyImmediate(_temporarySettings);
            _temporarySettings = null;
        }

        if (_camera != null)
        {
            Object.DestroyImmediate(_camera.gameObject);
            _camera = null;
        }

        if (_target != null)
        {
            Object.DestroyImmediate(_target);
            _target = null;
        }
    }

    // Each finger at its position, down; a finger already down moves there.
    protected static IEnumerator Touch(Touchscreen screen, UnityEngine.InputSystem.TouchPhase phase, params Vector2[] fingers)
    {
        for (var finger = 0; finger < fingers.Length; finger++)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = finger + 1, phase = phase, position = fingers[finger] });
        }

        yield return null;
        yield return null;
    }

    // The mouse at position with the left button down; held through each call it presses, and moved it drags.
    protected static IEnumerator Hold(Mouse mouse, Vector2 position)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left));
        yield return null;
        yield return null;
    }

    protected static IEnumerator Release(Mouse mouse, Vector2 position)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return null;
        yield return null;
    }

    protected void PlaceRightmost(TableSession table) => PlaceBy(table, spots => spots.OrderByDescending(slot => slot.TileX).First());

    protected void PlaceLowest(TableSession table) => PlaceBy(table, spots => spots.OrderBy(slot => slot.TileY).ThenBy(slot => slot.TileX).First());

    private void PlaceBy(TableSession table, System.Func<System.Collections.Generic.IReadOnlyList<LegalPlacement>, LegalPlacement> choose)
    {
        if (table.Snapshot.ConcealVisible)
        {
            table.ConfirmIncomingSeat();
            SkipTheWholeRecap();
        }

        var spot = choose(table.Snapshot.LegalPlacements);
        table.Place(spot.TileX, spot.TileY);
        SkipTheWholeRecap();
        if (table.Snapshot.ConcealVisible)
        {
            table.ConfirmIncomingSeat();
            SkipTheWholeRecap();
        }
    }

    // The power bar's slot for the power is lit: its own colour at full strength, not gray and dimmed.
    protected bool IsLit(SymbolId power)
    {
        var slot = LiveRect(PowerBar.SlotPrefix + power.Value);
        var face = slot.GetComponentsInChildren<Image>(false).Single(image => image.name == "Face");
        var lit = face.color != SplatPalette.Gray;
        Assert.That(slot.GetComponentInChildren<CanvasGroup>().alpha, lit ? Is.EqualTo(1f) : Is.LessThan(1f), power.Value + " alpha follows its colour");
        return lit;
    }

    // The power badges drawn anywhere but on the power bar and in a flying splash: on the drawn tile, a board tile, a preview or a recap.
    protected int BadgesOffTheBar() => _root.GetComponentsInChildren<Image>(false)
        .Count(image => image.name == "Rim" && image.transform.Find("Face/Icon") != null && !IsUnder(image.transform, "Powers") && !IsUnder(image.transform, "SplashBadge"));

    // Taps through whatever recap is playing, as a player would; nothing when none is.
    protected void SkipTheWholeRecap()
    {
        var recap = _root.GetComponent<TableView>().Recap;
        while (recap.IsPlaying)
        {
            LiveButton("RecapSkip").onClick.Invoke();
        }
    }

    // Where a board tile's centre sits relative to the middle of the board view, in canvas units.
    protected Vector2 TileCentreInView(string tileName, RectTransform view)
    {
        var tile = _root.GetComponentsInChildren<RectTransform>(false).First(rect => rect.name == tileName);
        var local = view.InverseTransformPoint(tile.TransformPoint(tile.rect.center));
        return new Vector2(local.x, local.y);
    }

    protected void AssertPips(string seatButton, int filled, int empty)
    {
        var pips = LiveButton(seatButton).GetComponentsInChildren<RectTransform>(false);
        Assert.That(pips.Count(rect => rect.name == "PipFilled"), Is.EqualTo(filled), seatButton + " filled pips");
        Assert.That(pips.Count(rect => rect.name == "PipEmpty"), Is.EqualTo(empty), seatButton + " empty pips");
    }

    // Every live slot named prefix + index holds one 5:7 fit-in-parent Card whose pattern is four splats.
    protected void AssertBlobbityCards(string prefix, int expected)
    {
        var slots = _root.GetComponentsInChildren<RectTransform>(false)
            .Where(rect => rect.name.StartsWith(prefix) && rect.name.Length > prefix.Length && char.IsDigit(rect.name[prefix.Length]))
            .ToArray();
        Assert.That(slots.Length, Is.EqualTo(expected), prefix + " slots");
        foreach (var slot in slots)
        {
            var card = slot.Find("Card");
            Assert.That(card, Is.Not.Null, slot.name + " has a Card");
            var fit = card.GetComponent<AspectRatioFitter>();
            Assert.That(fit, Is.Not.Null, slot.name + " card has a fitter");
            Assert.That(fit.aspectMode, Is.EqualTo(AspectRatioFitter.AspectMode.FitInParent));
            Assert.That(fit.aspectRatio, Is.EqualTo(5f / 7f).Within(0.01f));
            var splats = card.GetComponentsInChildren<Image>(false).Where(image => image.name == "Splat").ToArray();
            Assert.That(splats.Length, Is.EqualTo(4), slot.name + " splats");
        }
    }

    protected void AssertSetupShows(int seats, bool[] ai)
    {
        Assert.That(LiveButton("Start"), Is.Not.Null, "setup is on screen");
        Assert.That(ButtonFace("Seats" + seats), Is.EqualTo(SplatPalette.Ink));
        Assert.That(Ui.ToyFace(LiveButton("Seats" + seats)).Find("Label").GetComponent<Text>().color, Is.EqualTo(SplatPalette.Paper), "a chosen caption is white");
        Assert.That(LiveButtons("Human").Length, Is.EqualTo(seats));
        for (var i = 0; i < seats; i++)
        {
            Assert.That(ButtonFace((ai[i] ? "Ai" : "Human") + i), Is.EqualTo(SplatPalette.Ink), "seat " + i);
        }

        Assert.That(FindButton("First0"), Is.Null, "seat 1 always goes first, so setup offers no choice");
    }

    protected string[] HighlightedSeats() =>
        LiveButtons("Seat").Where(button => button.GetComponent<Image>().color.a > 0f).Select(button => button.name).ToArray();

    protected Color ButtonFace(string name) => Ui.ToyFace(LiveButton(name)).GetComponent<Image>().color;

    // Seat 1 is first, human, and places a tile that finishes its only claim needed to win.
    protected TableSession BeginFinishedGame(TableStart start, System.Action beforeWinning = null)
    {
        var purple = Cell.Color(OrdinaryCatalog.Purple);
        var table = NewTable();
        table.Begin(start, OneClaimSetup(start, new Tile(new TileId("start"), purple, purple, purple, purple), new Tile(new TileId("next"), purple, purple, purple, purple), BlankTile("pad")));
        table.ConfirmIncomingSeat();
        beforeWinning?.Invoke();
        table.Place(1, 0);
        Assert.That(table.Snapshot.Status.Kind, Is.EqualTo(TableStatusKind.Won), table.Snapshot.Status.Message);
        return table;
    }

    // Every blobbity is a purple row and one claim wins, so a purple tile beside a purple tile ends the game.
    protected static GameSetup OneClaimSetup(TableStart start, params Tile[] tiles)
    {
        var seats = start.SeatsInTurnOrder();
        return new GameSetup(
            seats,
            seats[0],
            OrdinaryCatalog.Colors,
            OrdinaryCatalog.NonScoringSymbols,
            OrdinaryCatalog.Patterns,
            1,
            Enumerable.Range(0, 16).Select(id => new BlobbityCard(new BlobbityId("m" + id), BlobbityPattern.Row, OrdinaryCatalog.Purple)).ToArray(),
            tiles);
    }

    protected TableSession BeginHumanTable(GameSetup setup)
    {
        var table = NewTable();
        table.Begin(TableStart.PassAndPlayDraft(), setup);
        table.ConfirmIncomingSeat();
        return table;
    }

    // An asymmetric start tile under a drawn tile with one rotate cell, so a turn shows in the cells.
    protected static GameSetup RotateSetup() => SetupFrom(
        new Tile(new TileId("start"), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Blue), Cell.Color(OrdinaryCatalog.Green), Cell.Color(OrdinaryCatalog.Purple)),
        new Tile(new TileId("spinner"), Cell.Symbol(OrdinaryCatalog.Rotate), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red)),
        BlankTile("pad"));

    // The first seat places a plain tile beside the start; the second seat then draws the tile with a bounce cell.
    protected static GameSetup BounceBoardSetup() => SetupFrom(
        BlankTile("start"),
        new Tile(new TileId("side"), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red)),
        new Tile(new TileId("lifter"), Cell.Symbol(OrdinaryCatalog.Bounce), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Red)),
        BlankTile("pad"));

    // Two humans: the first seat's second tile finishes a purple row beside the start, which claims both of its purple-row blobbities.
    protected static GameSetup PurpleRowSetup()
    {
        var purple = Cell.Color(OrdinaryCatalog.Purple);
        return SetupFrom(
            new[] { "a1", "a2", "b1", "b2", "r1", "r2", "r3", "r4" },
            new Tile(new TileId("start"), purple, purple, purple, purple),
            new Tile(new TileId("next"), purple, purple, purple, purple),
            BlankTile("pad"));
    }

    protected static Tile BlankTile(string id)
    {
        var blank = Cell.Symbol(OrdinaryCatalog.Blank);
        return new Tile(new TileId(id), blank, blank, blank, blank);
    }

    protected static string CellsOf(SeatView view) =>
        string.Join(";", view.Board.Cells.Select(cell => cell.CellX + "," + cell.CellY + ":" + cell.Value));

    protected static GameSetup StackSetup() => SetupWith(
        new Tile(new TileId("lid"), Cell.Symbol(OrdinaryCatalog.Stack), Cell.Color(OrdinaryCatalog.Red), Cell.Color(OrdinaryCatalog.Blue), Cell.Symbol(OrdinaryCatalog.Blank)));

    protected static GameSetup BounceSetup() => SetupWith(
        new Tile(new TileId("lid"), Cell.Symbol(OrdinaryCatalog.Bounce), Cell.Symbol(OrdinaryCatalog.Blank), Cell.Symbol(OrdinaryCatalog.Blank), Cell.Symbol(OrdinaryCatalog.Blank)));

    protected static GameSetup MixedSetup() => SetupWith(
        new Tile(new TileId("mixed"), Cell.Symbol(OrdinaryCatalog.Rotate), Cell.Symbol(OrdinaryCatalog.Bounce), Cell.Symbol(OrdinaryCatalog.Blank), Cell.Symbol(OrdinaryCatalog.Blank)));

    protected static GameSetup SetupWith(Tile drawn) => SetupFrom(BlankTile("start"), drawn, BlankTile("pad"));

    protected static GameSetup SetupFrom(params Tile[] tiles) =>
        SetupFrom(new[] { "a1", "a2", "b1", "b2", "spare" }, tiles);

    // A seat that claims draws a replacement, so a test that claims needs blobbities beyond the opening hands.
    protected static GameSetup SetupFrom(string[] blobbityIds, params Tile[] tiles)
    {
        var blobbities = blobbityIds
            .Select(id => new BlobbityCard(new BlobbityId(id), BlobbityPattern.Row, OrdinaryCatalog.Purple))
            .ToArray();
        var seats = TableStart.PassAndPlayDraft().SeatsInTurnOrder();
        return new GameSetup(
            seats,
            seats[0],
            OrdinaryCatalog.Colors,
            OrdinaryCatalog.NonScoringSymbols,
            OrdinaryCatalog.Patterns,
            OrdinaryCatalog.ClaimsRequiredToWin,
            blobbities,
            tiles);
    }

    // The live (not yet destroyed) cell of the pending tile's lattice.
    protected Vector2 PendingCellPosition(string cell) =>
        _root.GetComponentsInChildren<RectTransform>(false)
            .First(rect => rect.name == cell && IsUnder(rect, "Pending"))
            .anchoredPosition;

    protected static bool IsUnder(Transform node, string ancestor)
    {
        for (var parent = node.parent; parent != null; parent = parent.parent)
        {
            if (parent.name == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    protected RectTransform FindRect(string name)
    {
        foreach (var rect in _root.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == name)
            {
                return rect;
            }
        }

        return null;
    }

    // A re-render leaves the replaced buttons inactive until the frame ends, so only live ones count.
    protected Button LiveButton(string name) =>
        _root.GetComponentsInChildren<Button>(false).FirstOrDefault(button => button.name == name);

    protected RectTransform LiveRect(string name) =>
        _root.GetComponentsInChildren<RectTransform>(false).FirstOrDefault(rect => rect.name == name);

    // Taps a legal spot, which previews the drawn tile there, then presses Place.
    protected void PlaceAt(Button spot)
    {
        spot.onClick.Invoke();
        LiveButton("Place").onClick.Invoke();
    }

    protected Button[] LiveButtons(string prefix) =>
        _root.GetComponentsInChildren<Button>(false).Where(button => button.name.StartsWith(prefix)).ToArray();

    protected Button FindButton(string name)
    {
        foreach (var button in _root.GetComponentsInChildren<Button>(true))
        {
            if (button.name == name)
            {
                return button;
            }
        }

        return null;
    }

    protected static Text FindText(string name, Component within)
    {
        return within.GetComponentsInChildren<Text>(true).First(text => text.name == name);
    }

    protected Text FindText(string name)
    {
        foreach (var text in _root.GetComponentsInChildren<Text>(true))
        {
            if (text.name == name)
            {
                return text;
            }
        }

        return null;
    }
}
}
