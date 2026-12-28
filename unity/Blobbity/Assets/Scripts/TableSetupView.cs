namespace Blobbity.Player
{

using System;
using Blobbity.App;
using UnityEngine;
using UnityEngine.UI;

internal sealed class TableSetupView
{
    private const float PanelOutlineUnits = 8f;
    private const float PanelDropUnits = 14f;

    // The panel's rows, top to bottom, in canvas units, so it is as tall as its seat rows need and sits in the middle of the screen.
    private const float PaddingUnits = 40f;
    private const float TitleUnits = 110f;
    private const float SectionGapUnits = 30f;
    private const float ChoiceRowUnits = 110f;
    private const float SeatRowUnits = 120f;
    private const float SeatRowGapUnits = 14f;
    private const float FooterUnits = 120f;
    private const float FooterGapUnits = 24f;
    private const int SecondaryCaptionSize = 30;
    private const float AboutMarginUnits = 40f;
    private const float AboutButtonUnits = 120f;

    private readonly RectTransform _root;
    private TableStart _draft;

    public event Action<TableStart> Started;

    public event Action RulesRequested;

    public event Action SoundRequested;

    public event Action AboutRequested;

    public event Action TutorialRequested;

    public TableSetupView(RectTransform root)
    {
        _root = root;
    }

    public void Show(TableStart draft)
    {
        ReplaceDraft(draft.SeatCount, CopyFlags(draft));
    }

    private void Rebuild()
    {
        Ui.Clear(_root);
        var seatRowsUnits = _draft.SeatCount * (SeatRowUnits + SeatRowGapUnits);
        var height = PaddingUnits + TitleUnits + SectionGapUnits + ChoiceRowUnits + SectionGapUnits + seatRowsUnits + SectionGapUnits + FooterUnits + FooterGapUnits + FooterUnits + PaddingUnits + PanelDropUnits;
        var panel = Ui.Toy("Panel", _root, SplatPalette.Paper, Ui.Rounded, PanelOutlineUnits, PanelDropUnits);
        Ui.Anchored(panel.rectTransform, new Vector2(0.05f, 0.5f), new Vector2(0.95f, 0.5f), new Vector2(0f, -height / 2f), new Vector2(0f, height / 2f));
        var face = Ui.ToyFace(panel);

        var top = PaddingUnits;
        var title = Ui.Image("Title", face, Color.white, Ui.Wordmark);
        title.preserveAspect = true;
        Ui.Band(title.rectTransform, 0.05f, 0.95f, top, TitleUnits);
        top += TitleUnits + SectionGapUnits;
        PaintSeatCount(face, top);
        top += ChoiceRowUnits + SectionGapUnits;
        for (var i = 0; i < _draft.SeatCount; i++)
        {
            PaintSeatRow(face, i, top);
            top += SeatRowUnits + SeatRowGapUnits;
        }

        top += SectionGapUnits;
        PaintFooter(face, top);

        var about = Ui.Button("About", _root, Lang.Get("setup.about"), SplatPalette.Paper);
        Ui.Anchored(about.GetComponent<RectTransform>(), new Vector2(0.32f, 0f), new Vector2(0.68f, 0f), new Vector2(0f, AboutMarginUnits), new Vector2(0f, AboutMarginUnits + AboutButtonUnits));
        about.onClick.AddListener(() => AboutRequested?.Invoke());
    }

    private void PaintSeatCount(Transform face, float top)
    {
        var seats = Ui.Label("Seats", face, 40, SplatPalette.Ink, TextAnchor.MiddleLeft, FontWeight.SemiBold);
        Ui.Band(seats.rectTransform, 0.08f, 0.40f, top, ChoiceRowUnits);
        seats.text = Lang.Get("setup.seats");
        for (var count = 2; count <= 4; count++)
        {
            var chosen = count;
            var button = Ui.Choice("Seats" + count, face, count.ToString(), chosen == _draft.SeatCount);
            var x = 0.42f + ((count - 2) * 0.16f);
            Ui.Band(button.GetComponent<RectTransform>(), x, x + 0.14f, top, ChoiceRowUnits);
            button.onClick.AddListener(() => ReplaceDraft(chosen, ClampFlags(chosen)));
        }
    }

    private void PaintSeatRow(Transform face, int i, float top)
    {
        var critter = Ui.Rect("Critter" + i, face);
        Ui.Band(critter, 0.03f, 0.115f, top, SeatRowUnits);
        CritterPainter.PaintFitted(critter, i);
        var label = Ui.Label("Seat" + i, face, 36, SplatPalette.Ink, TextAnchor.MiddleLeft, FontWeight.SemiBold);
        Ui.Band(label.rectTransform, 0.125f, 0.29f, top, SeatRowUnits);
        label.text = Seats.NameOf(_draft.SeatAt(i));
        var human = Ui.Choice("Human" + i, face, Lang.Get("setup.human"), !_draft.IsAi(i));
        Ui.Band(human.GetComponent<RectTransform>(), 0.31f, 0.61f, top, SeatRowUnits);
        human.onClick.AddListener(() => SetAi(i, false));
        var ai = Ui.Choice("Ai" + i, face, Lang.Get("setup.ai"), _draft.IsAi(i));
        Ui.Band(ai.GetComponent<RectTransform>(), 0.62f, 0.92f, top, SeatRowUnits);
        ai.onClick.AddListener(() => SetAi(i, true));
    }

    private void PaintFooter(Transform face, float top)
    {
        var start = Ui.Button("Start", face, Lang.Get("setup.start"), SplatPalette.Go);
        Ui.Band(start.GetComponent<RectTransform>(), 0.08f, 0.92f, top, FooterUnits);
        start.onClick.AddListener(() => Started?.Invoke(_draft));
        var rules = Ui.Button("Rules", face, Lang.Get("setup.rules"), SplatPalette.Paper, fontSize: SecondaryCaptionSize);
        Ui.Band(rules.GetComponent<RectTransform>(), 0.08f, 0.3467f, top + FooterUnits + FooterGapUnits, FooterUnits);
        rules.onClick.AddListener(() => RulesRequested?.Invoke());
        var learn = Ui.Button("LearnToPlay", face, Lang.Get("setup.learn"), SplatPalette.Paper, fontSize: SecondaryCaptionSize);
        Ui.Band(learn.GetComponent<RectTransform>(), 0.3667f, 0.6333f, top + FooterUnits + FooterGapUnits, FooterUnits);
        learn.onClick.AddListener(() => TutorialRequested?.Invoke());
        var sound = Ui.Button("Sound", face, Lang.Get("setup.sound"), SplatPalette.Paper, fontSize: SecondaryCaptionSize);
        Ui.Band(sound.GetComponent<RectTransform>(), 0.6533f, 0.92f, top + FooterUnits + FooterGapUnits, FooterUnits);
        sound.onClick.AddListener(() => SoundRequested?.Invoke());
    }

    private void SetAi(int index, bool ai)
    {
        var flags = CopyFlags(_draft);
        flags[index] = ai;
        ReplaceDraft(_draft.SeatCount, flags);
    }

    private void ReplaceDraft(int seatCount, bool[] flags)
    {
        // The deck is always shuffled and seat 1 always goes first from setup, whatever Show was given.
        _draft = new TableStart(seatCount, flags, 0, shuffle: true);
        Rebuild();
    }

    private static bool[] CopyFlags(TableStart draft)
    {
        var flags = new bool[draft.SeatCount];
        for (var i = 0; i < flags.Length; i++)
        {
            flags[i] = draft.IsAi(i);
        }

        return flags;
    }

    private bool[] ClampFlags(int seatCount)
    {
        var flags = new bool[seatCount];
        for (var i = 0; i < seatCount; i++)
        {
            flags[i] = i < _draft.SeatCount && _draft.IsAi(i);
        }

        return flags;
    }
}
}
