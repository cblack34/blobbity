namespace Blobbity.Player
{

using Blobbity.App;
using Blobbity.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Runs before TableSession (-100), which subscribes to the screens this builds in Awake.
[DefaultExecutionOrder(-200)]
public sealed class TableView : MonoBehaviour
{
    private RectTransform _root;
    private RectTransform _safe;
    private RectTransform _play;
    private RectTransform _setup;
    private Rect _seenSafeArea;
    private int _seenScreenWidth;
    private int _seenScreenHeight;
    private ScreenOrientation _seenOrientation;
    private bool _seenSafeAreaFrame;
    private TablePlayView _playView;
    private TableSetupView _setupView;
    private RulesDeck _rules;
    private SoundPanel _sound;
    private AboutPanel _about;
    private DebugPanel _debug;
    private ResumePanel _resume;
    private TableSnapshot _rendered;
    private string _summary;
    private TutorialStep? _lesson;
    private ScreenReaderTree _screenReader;

    // The two screens, whose input events the session listens to. They are built in Awake, which runs before TableSession's
    // whether the session adds this component or finds it already there.
    internal TablePlayView PlayView => _playView;

    internal TableSetupView SetupView => _setupView;

    internal RecapPlayer Recap => _playView.Recap;

    internal RulesDeck Rules => _rules;

    internal SoundPanel Sound => _sound;

    internal AboutPanel About => _about;

    internal DebugPanel DebugMenu => _debug;

    internal ResumePanel Resume => _resume;

    internal ScreenReaderTree ScreenReader => _screenReader;

    private void Awake()
    {
        PaintCamera();
        BuildCanvas();
        ShowSetup(TableStart.PassAndPlayDraft(), GameStats.None);
    }

    // The overlay canvas does not track Screen.safeArea, so the inset is reapplied when it changes.
    // Lattices keep pixel sizes from the last Render, so that snapshot is painted again. Setup has none and stays put.
    private void Update()
    {
        _playView?.Tick(Time.unscaledDeltaTime);
        CloseTopModalOnBack();

        if (_safe != null && SafeAreaChanged())
        {
            ApplySafeArea();
        }
    }

    // Android's Back button arrives as Escape: it closes the rules (whose dim does not), or else the sound panel, or else About, or else Debug.
    private void CloseTopModalOnBack()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (_rules.IsOpen)
        {
            _rules.Hide();
        }
        else if (_sound.IsOpen)
        {
            _sound.Hide();
        }
        else if (_about.IsOpen)
        {
            _about.Hide();
        }
        else if (_debug.IsOpen)
        {
            _debug.Hide();
        }
    }

    private static void PaintCamera()
    {
        var camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = SplatPalette.Background;
    }

    public void ShowSetup(TableStart draft, GameStats stats)
    {
        _playView.CancelRecap();
        _rendered = null;
        _summary = null;
        _lesson = null;
        _play.gameObject.SetActive(false);
        _setup.gameObject.SetActive(true);
        _setupView.Show(draft, stats);
    }

    // A new game starts with its board centred, wherever the last one was scrolled.
    public void RenderNewGame(TableSnapshot snapshot, TutorialStep? lesson = null)
    {
        _playView.CancelRecap();
        _playView.NewGame();
        _sound.Hide();
        _resume.Hide();
        Render(snapshot, null, lesson);
    }

    // summary is what the last recap showed, in a line, or null. What the snapshot has pending (its recap, or the powers of its drawn tile) starts last: it may end at once, and a recap's end renders again.
    // lesson, in the guided first game, is the step whose words take the instruction line.
    public void Render(TableSnapshot snapshot, string summary = null, TutorialStep? lesson = null)
    {
        _rendered = snapshot;
        _summary = summary;
        _lesson = lesson;
        // A finished game has no Menu button, so the menu does not stay open over it.
        if (snapshot.Status.Kind is TableStatusKind.Won or TableStatusKind.Ended)
        {
            _sound.Hide();
        }

        _setup.gameObject.SetActive(false);
        _play.gameObject.SetActive(true);
        _playView.Render(snapshot, summary, lesson);
        _playView.PlayPending(snapshot);
    }

    private void BuildCanvas()
    {
        EnsureEventSystem();
        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        // A portrait phone: the layout is drawn 1080 units wide and takes whatever height the screen has.
        scaler.referenceResolution = new Vector2(Ui.ReferenceWidthUnits, 2340);
        scaler.matchWidthOrHeight = 0f;
        _root = canvasGo.GetComponent<RectTransform>();
        var background = Ui.Image("Background", _root, SplatPalette.Background);
        Ui.Stretch(background.rectTransform);
        BackgroundPainter.Paint(background.rectTransform);

        _safe = Ui.Rect("SafeArea", _root);
        ApplySafeArea();
        _play = Ui.Rect("Play", _safe);
        Ui.Stretch(_play);
        _setup = Ui.Rect("Setup", _safe);
        Ui.Stretch(_setup);
        _playView = new TablePlayView(_play);
        _setupView = new TableSetupView(_setup);
        _play.gameObject.SetActive(false);
        // Over both screens, so either can open it and it leaves them as they were.
        _rules = new RulesDeck(_safe);
        _setupView.RulesRequested += () => _rules.Show(OrdinaryCatalog.ClaimsRequiredToWin);
        _playView.RulesRequested += () => _rules.Show(_rendered.View.ClaimsRequiredToWin);
        // Also over both screens: Sound from setup, Menu from a game, which can go on to ask about quitting.
        _sound = new SoundPanel(_safe);
        _setupView.SoundRequested += _sound.ShowSetup;
        _playView.MenuRequested += _sound.ShowMenu;
        _sound.QuitRequested += _playView.AskToQuit;
        _about = new AboutPanel(_safe);
        _setupView.AboutRequested += _about.Show;
        _debug = new DebugPanel(_safe);
        _setupView.DebugRequested += _debug.Show;
        // Last, over the setup screen it opens on.
        _resume = new ResumePanel(_safe);
        _screenReader = gameObject.AddComponent<ScreenReaderTree>();
        _screenReader.Root = _safe;
    }

    private bool SafeAreaChanged() =>
        !_seenSafeAreaFrame
        || Screen.safeArea != _seenSafeArea
        || Screen.width != _seenScreenWidth
        || Screen.height != _seenScreenHeight
        || Screen.orientation != _seenOrientation;

    private void ApplySafeArea()
    {
        var safe = Screen.safeArea;
        var width = Screen.width;
        var height = Screen.height;
        _seenSafeArea = safe;
        _seenScreenWidth = width;
        _seenScreenHeight = height;
        _seenOrientation = Screen.orientation;
        _seenSafeAreaFrame = true;
        if (width <= 0 || height <= 0 || safe.width <= 0f || safe.height <= 0f)
        {
            Ui.Stretch(_safe);
        }
        else
        {
            var min = new Vector2(Mathf.Clamp01(safe.xMin / width), Mathf.Clamp01(safe.yMin / height));
            var max = new Vector2(Mathf.Clamp01(safe.xMax / width), Mathf.Clamp01(safe.yMax / height));
            if (max.x <= min.x || max.y <= min.y)
            {
                Ui.Stretch(_safe);
            }
            else
            {
                Ui.Anchored(_safe, min, max, Vector2.zero, Vector2.zero);
            }
        }

        RenderCurrentSnapshot();
    }

    internal void RenderCurrentSnapshot()
    {
        if (_rendered == null || _play == null || !_play.gameObject.activeSelf)
        {
            return;
        }

        // Anchor changes do not update child rects until the canvas lays out. The board measures those rects.
        Canvas.ForceUpdateCanvases();
        _playView.Render(_rendered, _summary, _lesson);
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        // Input System 1.19 assigns DefaultInputActions from OnEnable when no actions are set, including touch.
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.transform.SetParent(transform, false);
    }
}
}
