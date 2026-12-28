namespace Blobbity.Player.Tests
{

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Blobbity.App;
using Blobbity.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SoundPanelPlayModeTests : TableSessionFixture
{
    private readonly List<string> _played = new List<string>();

    [SetUp]
    public void ForgetWhatPlayed() => _played.Clear();

    protected override void TableCreated(GameObject root) => root.AddComponent<SfxPlayer>().Played += _played.Add;

    private SoundPanel Panel => _root.GetComponent<TableView>().Sound;

    private Slider SliderOf(string name) => LiveRect(name).GetComponent<Slider>();

    private Image FillOf(string name) => SliderOf(name).fillRect.GetComponent<Image>();

    private string CaptionOf(string name) => Ui.CaptionOf(LiveButton(name)).text;

    private static void Release(Slider slider) =>
        ExecuteEvents.Execute(slider.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerUpHandler);

    // The finger lands on the handle, so the slider does not jump to it.
    private static void Press(Slider slider) =>
        ExecuteEvents.Execute(slider.gameObject, new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, slider.handleRect.position) }, ExecuteEvents.pointerDownHandler);

    // A press on the track at this fraction of the slider's width, which the Slider answers by moving the value to it.
    private static void PressTrack(Slider slider, float fraction)
    {
        Canvas.ForceUpdateCanvases();
        var corners = new Vector3[4];
        slider.GetComponent<RectTransform>().GetWorldCorners(corners);
        var point = Vector3.Lerp(corners[0], corners[3], fraction);
        ExecuteEvents.Execute(slider.gameObject, new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, point) }, ExecuteEvents.pointerDownHandler);
    }

    private void TapDim() => LiveRect("SoundPanel").Find("Dim").GetComponent<Button>().onClick.Invoke();

    [Test]
    public void SetupSound_OpensTheSoundPanel_AndDoneClosesIt()
    {
        NewTable();

        LiveButton("Sound").onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.True);
        Assert.That(FindText("Title", LiveRect("SoundPanel")).text, Is.EqualTo("Sound"));
        Assert.That(LiveButton("SoundDone"), Is.Not.Null);
        Assert.That(LiveButton("MenuKeepPlaying"), Is.Null, "setup offers only Done");
        Assert.That(LiveButton("MenuQuit"), Is.Null, "there is no game to quit from setup");
        Assert.That(LiveRect("SoundPanel").Find("Panel").GetComponent<Image>().raycastTarget, Is.True, "a tap inside the panel does not reach the dim");
        LiveButton("SoundDone").onClick.Invoke();
        Assert.That(Panel.IsOpen, Is.False);
        Assert.That(LiveButton("Start"), Is.Not.Null, "setup is still there");
    }

    [Test]
    public void SetupSound_IsASecondaryButton_AndStartStaysTheOnlyGoButton()
    {
        NewTable();

        Assert.That(ButtonFace("Sound"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(ButtonFace("Start"), Is.EqualTo(SplatPalette.Go));
        var sound = LiveRect("Sound");
        Assert.That(sound.anchoredPosition.y, Is.EqualTo(LiveRect("Rules").anchoredPosition.y), "Sound shares a row with Rules");
        Assert.That(sound.anchoredPosition.y, Is.EqualTo(LiveRect("LearnToPlay").anchoredPosition.y), "Sound shares a row with Learn to play");
        Assert.That(sound.anchorMin.x, Is.GreaterThan(LiveRect("LearnToPlay").anchorMax.x), "Sound sits right of Learn to play");
        Assert.That(sound.anchoredPosition.y, Is.LessThan(LiveRect("Start").anchoredPosition.y), "the row sits under Start");
        Canvas.ForceUpdateCanvases();
        foreach (var name in new[] { "Rules", "LearnToPlay", "Sound" })
        {
            var rect = LiveRect(name);
            var caption = Ui.CaptionOf(LiveButton(name));
            Assert.That(rect.rect.height, Is.GreaterThanOrEqualTo(120f), name + " is tall enough to tap");
            Assert.That(caption.preferredWidth, Is.LessThanOrEqualTo(Ui.ToyFace(LiveButton(name)).rect.width), name + " keeps its caption on one line");
        }
    }

    [Test]
    public void ATapOnTheDim_ClosesThePanel()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        TapDim();

        Assert.That(Panel.IsOpen, Is.False);
    }

    [UnityTest]
    public IEnumerator Escape_ClosesThePanel()
    {
        var table = NewTable();
        LiveButton("Sound").onClick.Invoke();
        yield return WithLiveInput<Keyboard>(table, PressEscape);
        Assert.That(Panel.IsOpen, Is.False);
    }

    private IEnumerator PressEscape(Camera camera, Keyboard keyboard)
    {
        Assert.That(Panel.IsOpen, Is.True);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        yield return null;
        yield return null;
    }

    [Test]
    public void InGame_MenuReplacesQuit_AndOpensTheSoundPanelTitledMenu()
    {
        BeginHumanTable(LongRowSetup());

        Assert.That(LiveButton("Quit"), Is.Null);
        Assert.That(CaptionOf("Menu"), Is.EqualTo("Menu"));
        LiveButton("Menu").onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.True);
        Assert.That(FindText("Title", LiveRect("SoundPanel")).text, Is.EqualTo("Menu"));
        Assert.That(LiveButton("SoundDone"), Is.Null, "a game offers Keep playing and Quit game");
        Assert.That(CaptionOf("MenuKeepPlaying"), Is.EqualTo("Keep playing"));
        Assert.That(CaptionOf("MenuQuit"), Is.EqualTo("Quit game"));
    }

    [Test]
    public void InGame_KeepPlayingAndTheDim_CloseTheMenuWithTheGameAsItWas()
    {
        var table = BeginHumanTable(LongRowSetup());
        var before = table.Snapshot;

        LiveButton("Menu").onClick.Invoke();
        LiveButton("MenuKeepPlaying").onClick.Invoke();
        Assert.That(Panel.IsOpen, Is.False);
        LiveButton("Menu").onClick.Invoke();
        TapDim();

        Assert.That(Panel.IsOpen, Is.False);
        Assert.That(table.Snapshot, Is.SameAs(before));
    }

    [Test]
    public void TheMenu_ClosesWhenTheGameIsWon_AndWhenANewGameStarts()
    {
        var table = BeginFinishedGame(TableStart.PassAndPlayDraft(), () =>
        {
            LiveButton("Menu").onClick.Invoke();
            Assert.That(Panel.IsOpen, Is.True);
        });

        Assert.That(Panel.IsOpen, Is.False, "a finished game has no Menu button, so its menu does not stay open");
        Assert.That(LiveButton("Menu"), Is.Null);

        table.PlayAgain();
        LiveButton("Menu").onClick.Invoke();
        Assert.That(Panel.IsOpen, Is.True);
        table.PlayAgain();
        Assert.That(Panel.IsOpen, Is.False, "a new game starts with the menu closed");
    }

    [Test]
    public void InGame_QuitGame_ClosesTheMenuAndAsksBeforeQuitting()
    {
        BeginHumanTable(LongRowSetup());
        LiveButton("Menu").onClick.Invoke();

        LiveButton("MenuQuit").onClick.Invoke();

        Assert.That(Panel.IsOpen, Is.False);
        Assert.That(LiveRect("QuitPanel"), Is.Not.Null, "Quit game still asks first");
        Assert.That(FindText("Title", LiveRect("QuitPanel")).text, Is.EqualTo("Quit this game?"));
    }

    [Test]
    public void EachSliderAndSegment_WritesItsSetting_AndShowsItInWords()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        SliderOf("AllSlider").value = 0.3f;
        SliderOf("MusicSlider").value = 0.2f;
        SliderOf("EffectsSlider").value = 0.7f;
        Assert.That(SoundSettings.OverallVolume, Is.EqualTo(0.3f));
        Assert.That(AudioListener.volume, Is.EqualTo(0.3f));
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.2f));
        Assert.That(SoundSettings.SfxVolume, Is.EqualTo(0.7f));

        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink), "the current state is the filled segment");
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(Ui.CaptionOf(LiveButton("MusicOn")).color, Is.EqualTo(SplatPalette.Paper));
        LiveButton("MusicOn").onClick.Invoke();
        Assert.That(SoundSettings.MusicMuted, Is.False, "tapping the current state does nothing");
        LiveButton("MusicOff").onClick.Invoke();
        LiveButton("EffectsOff").onClick.Invoke();
        Assert.That(SoundSettings.MusicMuted, Is.True);
        Assert.That(SoundSettings.SfxMuted, Is.True);
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Paper));
        LiveButton("MusicOn").onClick.Invoke();
        Assert.That(SoundSettings.MusicMuted, Is.False);
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.2f), "turning it off and on keeps the level");
    }

    [Test]
    public void Reopened_ShowsTheSavedLevels()
    {
        NewTable();
        SoundSettings.OverallVolume = 0.4f;
        SoundSettings.MusicVolume = 0.9f;
        SoundSettings.MusicMuted = true;
        SoundSettings.SfxVolume = 0.1f;

        LiveButton("Sound").onClick.Invoke();

        Assert.That(SliderOf("AllSlider").value, Is.EqualTo(0.4f));
        Assert.That(SliderOf("MusicSlider").value, Is.EqualTo(0.9f));
        Assert.That(SliderOf("EffectsSlider").value, Is.EqualTo(0.1f));
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("EffectsOn"), Is.EqualTo(SplatPalette.Ink));
        LiveButton("SoundDone").onClick.Invoke();
        SoundSettings.Reload();
        LiveButton("Sound").onClick.Invoke();
        Assert.That(SliderOf("MusicSlider").value, Is.EqualTo(0.9f), "what the panel set is what a new launch reads");
    }

    [Test]
    public void MovingAChannelThatIsOff_TurnsItOn()
    {
        NewTable();
        SoundSettings.MusicMuted = true;
        SoundSettings.SfxMuted = true;
        LiveButton("Sound").onClick.Invoke();
        Assert.That(ButtonFace("EffectsOff"), Is.EqualTo(SplatPalette.Ink));

        SliderOf("MusicSlider").value = 0.8f;
        SliderOf("EffectsSlider").value = 0.6f;

        Assert.That(SoundSettings.MusicMuted, Is.False);
        Assert.That(SoundSettings.SfxMuted, Is.False);
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("EffectsOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.8f));
        Assert.That(SoundSettings.SfxVolume, Is.EqualTo(0.6f));
    }

    [Test]
    public void DraggingAChannelToZero_TurnsItOff_AndKeepsTheVolumeAtZero()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        SliderOf("MusicSlider").value = 0f;
        SliderOf("EffectsSlider").value = 0f;

        Assert.That(SoundSettings.MusicMuted, Is.True);
        Assert.That(SoundSettings.SfxMuted, Is.True);
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0f));
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("EffectsOff"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(FillOf("MusicSlider").color, Is.EqualTo(SplatPalette.Gray));
    }

    [Test]
    public void TurningOnAChannelAtZero_RestoresTheLastAudibleLevel()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();
        SliderOf("MusicSlider").value = 0.7f;
        SliderOf("EffectsSlider").value = 0.4f;
        Press(SliderOf("MusicSlider"));
        Press(SliderOf("EffectsSlider"));
        SliderOf("MusicSlider").value = 0f;
        SliderOf("EffectsSlider").value = 0f;
        _played.Clear();

        LiveButton("MusicOn").onClick.Invoke();
        LiveButton("EffectsOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.7f).Within(0.001f));
        Assert.That(SoundSettings.SfxVolume, Is.EqualTo(0.4f).Within(0.001f));
        Assert.That(SoundSettings.MusicMuted, Is.False);
        Assert.That(SoundSettings.SfxMuted, Is.False);
        Assert.That(SliderOf("MusicSlider").value, Is.EqualTo(0.7f).Within(0.001f));
        Assert.That(SliderOf("EffectsSlider").value, Is.EqualTo(0.4f).Within(0.001f));
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(_played, Is.EqualTo(new[] { "place" }), "the sample plays on turning the effects on");
    }

    [Test]
    public void ADragDownToZero_ThenOn_RestoresTheLevelFromBeforeTheDrag()
    {
        NewTable();
        SoundSettings.MusicVolume = 0.8f;
        LiveButton("Sound").onClick.Invoke();
        var music = SliderOf("MusicSlider");

        Press(music);
        foreach (var value in new[] { 0.5f, 0.2f, 0.05f, 0.01f, 0f })
        {
            music.value = value;
        }

        Release(music);
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Ink));
        LiveButton("MusicOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.8f).Within(0.001f));
        Assert.That(SoundSettings.MusicMuted, Is.False);
        Assert.That(music.value, Is.EqualTo(0.8f).Within(0.001f));
    }

    [Test]
    public void AJumpToZeroWithNoPress_ThenOn_RestoresTheLevelTheChannelHadOnOpening()
    {
        NewTable();
        SoundSettings.MusicVolume = 0.8f;
        LiveButton("Sound").onClick.Invoke();

        SliderOf("MusicSlider").value = 0f;
        LiveButton("MusicOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.8f));
    }

    [Test]
    public void ATrackTapAtZero_ThenOn_RestoresTheLevelBeforeTheTap()
    {
        NewTable();
        SoundSettings.MusicVolume = 0.8f;
        LiveButton("Sound").onClick.Invoke();
        var music = SliderOf("MusicSlider");
        Press(music);
        music.value = 0.6f;
        Release(music);

        PressTrack(music, 0f);
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0f), "the tap moved the slider to zero");
        Release(music);
        LiveButton("MusicOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.6f).Within(0.001f));
    }

    [Test]
    public void ATrackPressNearZero_ThenADragToZero_ThenOn_RestoresTheLevelBeforeThePress()
    {
        NewTable();
        SoundSettings.MusicVolume = 0.8f;
        LiveButton("Sound").onClick.Invoke();
        var music = SliderOf("MusicSlider");

        PressTrack(music, 0.25f);
        Assert.That(SoundSettings.MusicVolume, Is.InRange(0.01f, 0.3f), "the press moved the slider near zero");
        music.value = 0f;
        Release(music);
        LiveButton("MusicOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.8f).Within(0.001f));
    }

    [Test]
    public void ReopeningAtZero_ThenOn_RestoresTheDefault_NotALevelFromTheEarlierOpening()
    {
        NewTable();
        SoundSettings.MusicVolume = 0.8f;
        LiveButton("Sound").onClick.Invoke();
        SliderOf("MusicSlider").value = 0f;
        LiveButton("SoundDone").onClick.Invoke();

        LiveButton("Sound").onClick.Invoke();
        LiveButton("MusicOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(SoundSettings.DefaultMusicVolume));
    }

    [Test]
    public void RaisingASavedZeroVolume_TurnsTheChannelOn_AndRepaintsIt()
    {
        NewTable();
        SoundSettings.MusicVolume = 0f;
        SoundSettings.SfxVolume = 0f;
        LiveButton("Sound").onClick.Invoke();
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Ink));

        SliderOf("MusicSlider").value = 0.4f;
        SliderOf("EffectsSlider").value = 0.9f;

        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(FillOf("MusicSlider").color, Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("EffectsOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("EffectsOff"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(FillOf("EffectsSlider").color, Is.EqualTo(SplatPalette.Ink));
    }

    [Test]
    public void TurningOnAChannelAtZeroWithNoEarlierLevel_RestoresItsDefault()
    {
        NewTable();
        SoundSettings.MusicVolume = 0f;
        SoundSettings.SfxVolume = 0f;
        LiveButton("Sound").onClick.Invoke();

        LiveButton("MusicOn").onClick.Invoke();
        LiveButton("EffectsOn").onClick.Invoke();

        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(SoundSettings.DefaultMusicVolume));
        Assert.That(SoundSettings.SfxVolume, Is.EqualTo(SoundSettings.DefaultSfxVolume));
        Assert.That(SoundSettings.MusicLevel, Is.GreaterThan(0f));
        Assert.That(SoundSettings.SfxLevel, Is.GreaterThan(0f));
    }

    [Test]
    public void MovingAChannelUpFromZero_TurnsItBackOn()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();
        SliderOf("MusicSlider").value = 0f;

        SliderOf("MusicSlider").value = 0.3f;

        Assert.That(SoundSettings.MusicMuted, Is.False);
        Assert.That(SoundSettings.MusicVolume, Is.EqualTo(0.3f));
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(FillOf("MusicSlider").color, Is.EqualTo(SplatPalette.Ink));
    }

    [Test]
    public void OpeningWithASavedVolumeOfZero_ShowsOff_EvenWhenNotMuted()
    {
        NewTable();
        SoundSettings.MusicVolume = 0f;
        SoundSettings.MusicMuted = false;

        LiveButton("Sound").onClick.Invoke();

        Assert.That(ButtonFace("MusicOff"), Is.EqualTo(SplatPalette.Ink));
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Paper));
        Assert.That(FillOf("MusicSlider").color, Is.EqualTo(SplatPalette.Gray));
    }

    [Test]
    public void TheAllSoundSlider_AtZero_ChangesNoChannel()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        SliderOf("AllSlider").value = 0f;

        Assert.That(SoundSettings.MusicMuted, Is.False);
        Assert.That(SoundSettings.SfxMuted, Is.False);
        Assert.That(ButtonFace("MusicOn"), Is.EqualTo(SplatPalette.Ink));
    }

    [Test]
    public void ReleasingTheEffectsSlider_PlaysASampleAtTheNewLevel_ButTheMusicSliderDoesNot()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        SliderOf("MusicSlider").value = 0.6f;
        Release(SliderOf("MusicSlider"));
        Assert.That(_played, Is.Empty, "dragging does not play, and the music slider has no sample");
        SliderOf("EffectsSlider").value = 0.5f;
        Assert.That(_played, Is.Empty, "the sample waits for the release");
        Release(SliderOf("EffectsSlider"));

        Assert.That(_played, Is.EqualTo(new[] { "place" }));
    }

    [Test]
    public void TurningTheEffectsOn_PlaysASample_ButTurningThemOffIsSilent()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        LiveButton("EffectsOff").onClick.Invoke();
        Assert.That(_played, Is.Empty, "off is silent");
        LiveButton("EffectsOff").onClick.Invoke();
        Assert.That(_played, Is.Empty, "tapping the current state does nothing");
        LiveButton("EffectsOn").onClick.Invoke();

        Assert.That(_played, Is.EqualTo(new[] { "place" }));
    }

    [Test]
    public void ReleasingTheAllSoundSlider_PlaysASample()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();

        Release(SliderOf("AllSlider"));

        Assert.That(_played, Is.EqualTo(new[] { "place" }));
    }

    [Test]
    public void EverySliderAndSegment_IsAtLeastAFingerTall()
    {
        NewTable();
        LiveButton("Sound").onClick.Invoke();
        Canvas.ForceUpdateCanvases();

        foreach (var name in new[] { "AllSlider", "MusicSlider", "EffectsSlider", "MusicOn", "MusicOff", "EffectsOn", "EffectsOff" })
        {
            Assert.That(LiveRect(name).rect.height, Is.GreaterThanOrEqualTo(120f), name);
        }

        foreach (var name in new[] { "MusicOn", "MusicOff", "EffectsOn", "EffectsOff" })
        {
            Assert.That(LiveRect(name).rect.width, Is.GreaterThanOrEqualTo(120f), name);
        }

        var starts = LiveRect("SoundPanel").GetComponentsInChildren<Slider>().Select(slider => slider.GetComponent<RectTransform>().anchorMin.x).Distinct();
        Assert.That(starts.Count(), Is.EqualTo(1), "the three sliders start at the same x");

        foreach (var slider in LiveRect("SoundPanel").GetComponentsInChildren<Slider>())
        {
            Assert.That(slider.handleRect.rect.height, Is.GreaterThanOrEqualTo(100f), slider.name + " handle");
            Assert.That(slider.GetComponent<Image>().raycastTarget, Is.True, slider.name + " takes the touch over its whole height");
        }
    }
}
}
