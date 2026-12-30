namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.UI;

// The sound levels over a dimmed screen: one volume for everything, then the music and the sound effects, each with an On | Off pair and a volume,
// then the haptics switch, an On | Off pair.
// A change is saved and heard at once; there is nothing to confirm. Setup opens it as "Sound" with Done; a game opens it as "Menu" with Keep playing
// and Quit game. Done, Keep playing, or a tap on the dim closes it. A channel at volume zero is off, and moving the volume of a channel that is off turns it on.
internal sealed class SoundPanel
{
    private const float PanelHeightUnits = 940f;
    private const float PaddingUnits = 40f;
    private const float TitleUnits = 110f;
    private const float SectionGapUnits = 30f;
    private const float RowUnits = 120f;
    private const float RowGapUnits = 20f;
    private const float ButtonUnits = 120f;

    private static readonly Levels MusicLevels = new Levels(() => SoundSettings.MusicVolume, value => SoundSettings.MusicVolume = value, () => SoundSettings.MusicMuted, value => SoundSettings.MusicMuted = value, SoundSettings.DefaultMusicVolume);
    private static readonly Levels EffectsLevels = new Levels(() => SoundSettings.SfxVolume, value => SoundSettings.SfxVolume = value, () => SoundSettings.SfxMuted, value => SoundSettings.SfxMuted = value, SoundSettings.DefaultSfxVolume);

    private readonly RectTransform _root;
    private readonly Text _title;
    private readonly Slider _overall;
    private readonly Channel _music;
    private readonly Channel _effects;
    private readonly Button _hapticsOn;
    private readonly Button _hapticsOff;
    private readonly Button _done;
    private readonly Button _keep;
    private readonly Button _quit;

    // The player moved the sound-effect volume or turned the effects on, and should hear a sound at the new level.
    public event Action SampleRequested;

    // The player chose Quit game from the menu; the panel has closed itself.
    public event Action QuitRequested;

    public SoundPanel(RectTransform parent)
    {
        _root = Ui.Rect("SoundPanel", parent);
        Ui.Stretch(_root);
        var (dim, panel) = Ui.ModalPanel(_root, 0.06f, PanelHeightUnits);
        dim.onClick.AddListener(Hide);
        // Catches taps inside the panel, so only the dim around it closes it.
        panel.raycastTarget = true;
        var face = Ui.ToyFace(panel);

        _title = Ui.Label("Title", face, 64, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.ExtraBold);
        Ui.Band(_title.rectTransform, 0.05f, 0.95f, PaddingUnits, TitleUnits);

        var top = PaddingUnits + TitleUnits + SectionGapUnits;
        AddLabel(face, "All", "sound.all", top);
        _overall = AddSlider(face, "AllSlider", top, RequestSample).Slider;
        _overall.onValueChanged.AddListener(value => SoundSettings.OverallVolume = value);
        top += RowUnits + RowGapUnits;
        _music = AddChannel(face, "Music", "sound.music", top, MusicLevels, null);
        top += RowUnits + RowGapUnits;
        _effects = AddChannel(face, "Effects", "sound.effects", top, EffectsLevels, RequestSample);
        top += RowUnits + RowGapUnits;
        AddLabel(face, "Haptics", "sound.haptics", top);
        (_hapticsOn, _hapticsOff) = AddOnOff(face, "Haptics", top);
        _hapticsOn.onClick.AddListener(() => ChooseHaptics(true));
        _hapticsOff.onClick.AddListener(() => ChooseHaptics(false));
        top += RowUnits + SectionGapUnits;

        _done = AddButton(face, "SoundDone", "sound.done", 0.08f, 0.92f, top);
        _done.onClick.AddListener(Hide);
        _keep = AddButton(face, "MenuKeepPlaying", "menu.keep", 0.06f, 0.48f, top);
        _keep.onClick.AddListener(Hide);
        _quit = AddButton(face, "MenuQuit", "menu.quit", 0.52f, 0.94f, top);
        _quit.onClick.AddListener(() =>
        {
            Hide();
            QuitRequested?.Invoke();
        });
        Hide();
    }

    public bool IsOpen => _root.gameObject.activeSelf;

    // From setup: titled Sound, closed by Done.
    public void ShowSetup() => Show("sound.title", inGame: false);

    // From a game: titled Menu, closed by Keep playing, or left by Quit game.
    public void ShowMenu() => Show("menu.title", inGame: true);

    public void Hide() => _root.gameObject.SetActive(false);

    private void Show(string titleKey, bool inGame)
    {
        _title.text = Lang.Get(titleKey);
        _done.gameObject.SetActive(!inGame);
        _keep.gameObject.SetActive(inGame);
        _quit.gameObject.SetActive(inGame);
        _root.SetAsLastSibling();
        _root.gameObject.SetActive(true);
        _overall.SetValueWithoutNotify(SoundSettings.OverallVolume);
        _music.Open();
        _effects.Open();
        PaintHaptics();
    }

    // Turning haptics on taps once, so the player feels it at once as they hear a sound at a new level.
    private void ChooseHaptics(bool on)
    {
        if (Haptics.On == on)
        {
            return;
        }

        Haptics.On = on;
        PaintHaptics();
        Haptics.Fire(HapticStrength.Light);
    }

    private void PaintHaptics()
    {
        Ui.PaintChoice(_hapticsOn, Haptics.On);
        Ui.PaintChoice(_hapticsOff, !Haptics.On);
    }

    private void RequestSample() => SampleRequested?.Invoke();

    private static void AddLabel(Transform face, string name, string key, float top)
    {
        var label = Ui.Label(name + "Label", face, 40, SplatPalette.Ink, TextAnchor.MiddleLeft, FontWeight.SemiBold);
        Ui.Band(label.rectTransform, 0.05f, 0.29f, top, RowUnits);
        label.text = Lang.Get(key);
    }

    private static Button AddButton(Transform face, string name, string key, float minX, float maxX, float top)
    {
        var button = Ui.Button(name, face, Lang.Get(key), SplatPalette.Paper);
        Ui.Band(button.GetComponent<RectTransform>(), minX, maxX, top, ButtonUnits);
        return button;
    }

    // A slider at the right of the row; sample, if given, runs when the finger lifts.
    private static (Slider Slider, Image Fill, PressRelay Press) AddSlider(Transform face, string name, float top, Action sample)
    {
        var slider = Ui.Slider(name, face);
        Ui.Band(slider.Slider.GetComponent<RectTransform>(), 0.60f, 0.95f, top, RowUnits);
        slider.Press.Released += sample;
        return slider;
    }

    // A channel's row: its name, an On | Off pair, and its volume. sample, if given, runs when the finger lifts off the volume or a segment changes the state.
    private static Channel AddChannel(Transform face, string name, string key, float top, Levels levels, Action sample)
    {
        AddLabel(face, name, key, top);
        var (on, off) = AddOnOff(face, name, top);
        var (slider, fill, press) = AddSlider(face, name + "Slider", top, sample);
        return new Channel(on, off, slider, fill, press, levels, sample);
    }

    // The On | Off pair in the middle of a row.
    private static (Button On, Button Off) AddOnOff(Transform face, string name, float top)
    {
        var on = Ui.Choice(name + "On", face, Lang.Get("sound.on"), true);
        Ui.Band(on.GetComponent<RectTransform>(), 0.29f, 0.43f, top, RowUnits);
        var off = Ui.Choice(name + "Off", face, Lang.Get("sound.off"), false);
        Ui.Band(off.GetComponent<RectTransform>(), 0.44f, 0.58f, top, RowUnits);
        return (on, off);
    }

    // How to read and set one channel's saved volume and mute.
    private readonly struct Levels
    {
        public Levels(Func<float> volume, Action<float> setVolume, Func<bool> muted, Action<bool> setMuted, float defaultVolume)
        {
            Volume = volume;
            SetVolume = setVolume;
            Muted = muted;
            SetMuted = setMuted;
            DefaultVolume = defaultVolume;
        }

        public Func<float> Volume { get; }

        public Action<float> SetVolume { get; }

        public Func<bool> Muted { get; }

        public Action<bool> SetMuted { get; }

        public float DefaultVolume { get; }
    }

    // One channel's controls and rules: the filled segment is its state, a tap on the other segment changes it, and moving the volume of a channel
    // that is off turns it on. An off channel's bar is gray, though it keeps its level. A volume of zero is off, and turning on never leaves it silent.
    private sealed class Channel
    {
        private readonly Button _on;
        private readonly Button _off;
        private readonly Slider _slider;
        private readonly Image _fill;
        private readonly Levels _levels;
        private readonly Action _sample;
        private float _lastAudible;

        public Channel(Button on, Button off, Slider slider, Image fill, PressRelay press, Levels levels, Action sample)
        {
            _on = on;
            _off = off;
            _slider = slider;
            _fill = fill;
            _levels = levels;
            _sample = sample;
            on.onClick.AddListener(() => Choose(false));
            off.onClick.AddListener(() => Choose(true));
            slider.onValueChanged.AddListener(Move);
            press.Pressed += RememberLevel;
        }

        // The panel opens on this channel: what it is set to is a level On can come back to, and nothing from an earlier opening is.
        public void Open()
        {
            _lastAudible = 0f;
            RememberLevel();
            Paint();
        }

        private void Paint()
        {
            var off = IsOff;
            _slider.SetValueWithoutNotify(_levels.Volume());
            Ui.PaintChoice(_on, !off);
            Ui.PaintChoice(_off, off);
            _fill.color = off ? SplatPalette.Gray : SplatPalette.Ink;
        }

        private bool IsSilent => _levels.Volume() <= 0f;

        private bool IsOff => _levels.Muted() || IsSilent;

        private void Choose(bool mute)
        {
            if (IsOff == mute)
            {
                return;
            }

            if (!mute && IsSilent)
            {
                _levels.SetVolume(_lastAudible > 0f ? _lastAudible : _levels.DefaultVolume);
            }

            _levels.SetMuted(mute);
            Paint();
            _sample?.Invoke();
        }

        private void RememberLevel()
        {
            if (!IsSilent)
            {
                _lastAudible = _levels.Volume();
            }
        }

        private void Move(float value)
        {
            _levels.SetVolume(value);
            var mute = value <= 0f;
            if (_levels.Muted() != mute)
            {
                _levels.SetMuted(mute);
            }

            Paint();
        }
    }
}
}
