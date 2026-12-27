namespace Blobbity.Player
{

using System;
using Blobbity.Rules;
using UnityEngine;
using UnityEngine.UI;

// The rules as a short deck of pages over a dimmed screen, one topic and one picture each. Swipe or Back and Next move between pages,
// the dots show where the reader is, and Close or Done on the last page closes it. It only shows words and pictures: what is under it
// is left as it was. It reopens on the page last read, so a lookup mid-game does not start over; after Done it starts from the first.
internal sealed class RulesDeck
{
    public const int PageCount = 6;

    private const float PanelHeightUnits = 1320f;
    private const float ScreenMarginUnits = 40f;
    private const float OutlineUnits = 8f;
    private const float DropUnits = 14f;
    private const float ButtonUnits = 120f;
    private const float EdgeUnits = 36f;
    private const float DotUnits = 34f;
    private const float BadgeWidth = 0.26f;

    private readonly RectTransform _root;
    private readonly Text _title;
    private readonly Text _body;
    private readonly RectTransform _picture;
    private readonly RectTransform _dots;
    private readonly Button _back;
    private readonly Button _next;
    private readonly RectTransform _panel;
    private int _page;
    private int _claimsToWin;

    public RulesDeck(RectTransform parent)
    {
        _root = Ui.Rect("RulesDeck", parent);
        Ui.Stretch(_root);
        // The dim takes taps so nothing under the deck does, but does not close it: a stray tap should not lose the reader's place.
        var dim = Ui.Tappable(Ui.Image("Dim", _root, SplatPalette.Overlay));
        Ui.Stretch(dim.GetComponent<RectTransform>());

        var panel = Ui.Toy("Panel", _root, SplatPalette.Paper, Ui.Rounded, OutlineUnits, DropUnits);
        panel.raycastTarget = true;
        _panel = panel.rectTransform;
        _panel.anchorMin = new Vector2(0.04f, 0.5f);
        _panel.anchorMax = new Vector2(0.96f, 0.5f);
        panel.gameObject.AddComponent<Swipe>().Swiped += direction => Turn(-direction);
        var face = Ui.ToyFace(panel);

        var close = Ui.Button("CloseRules", face, Lang.Get("rules.close"), SplatPalette.Paper);
        Top(close.GetComponent<RectTransform>(), 0.66f, 0.95f, EdgeUnits, ButtonUnits);
        close.onClick.AddListener(Hide);

        _title = Ui.Label("RulesTitle", face, 64, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.ExtraBold);
        Top(_title.rectTransform, 0.04f, 0.96f, 180f, 100f);
        _picture = Ui.Rect("RulesPicture", face);
        Top(_picture, 0.04f, 0.96f, 300f, 500f);
        _body = Ui.Label("RulesBody", face, 40, SplatPalette.Ink, TextAnchor.UpperCenter);
        _body.horizontalOverflow = HorizontalWrapMode.Wrap;
        Top(_body.rectTransform, 0.07f, 0.93f, 820f, 300f);

        _back = Ui.Button("RulesBack", face, Lang.Get("rules.back"), SplatPalette.Paper);
        Bottom(_back.GetComponent<RectTransform>(), 0.05f, 0.33f);
        _back.onClick.AddListener(() => Turn(-1));
        _next = Ui.Button("RulesNext", face, Lang.Get("rules.next"), SplatPalette.Paper);
        Bottom(_next.GetComponent<RectTransform>(), 0.67f, 0.95f);
        _next.onClick.AddListener(() =>
        {
            if (IsLastPage)
            {
                _page = 0;
                Hide();
                return;
            }

            Turn(1);
        });
        _dots = Ui.Rect("RulesDots", face);
        Bottom(_dots, 0.35f, 0.65f);

        _root.gameObject.SetActive(false);
    }

    public bool IsOpen => _root.gameObject.activeSelf;

    public int Page => _page;

    private bool IsLastPage => _page == PageCount - 1;

    public void Show(int claimsToWin)
    {
        _claimsToWin = claimsToWin;
        _root.SetAsLastSibling();
        // Shown first: the cards measure their slots, and a slot under an inactive parent has no size to measure.
        _root.gameObject.SetActive(true);
        // As tall as its content, but never past a short screen.
        var height = Mathf.Min(PanelHeightUnits, _root.rect.height - (2f * ScreenMarginUnits));
        _panel.offsetMin = new Vector2(0f, -height / 2f);
        _panel.offsetMax = new Vector2(0f, height / 2f);
        Paint();
    }

    public void Hide() => _root.gameObject.SetActive(false);

    // Moves by step pages, staying inside the deck; a swipe past either end does nothing.
    private void Turn(int step)
    {
        var page = Math.Clamp(_page + step, 0, PageCount - 1);
        if (page == _page)
        {
            return;
        }

        _page = page;
        Paint();
    }

    private void Paint()
    {
        var number = _page + 1;
        _title.text = Lang.Get("rules.title." + number);
        _body.text = Lang.Get("rules.body." + number, ("win", Lang.Count("rules.win", _claimsToWin)));
        Ui.SetEnabled(_back, _page > 0);
        Ui.CaptionOf(_next).text = Lang.Get(IsLastPage ? "rules.done" : "rules.next");
        PaintDots();
        Ui.Clear(_picture);
        Canvas.ForceUpdateCanvases();
        PaintPicture();
    }

    private void PaintDots()
    {
        Ui.Clear(_dots);
        for (var i = 0; i < PageCount; i++)
        {
            var x = (i + 0.5f) / PageCount;
            var dot = Ui.Outlined("Dot" + i, _dots, SplatPalette.Ink, i == _page ? SplatPalette.Ink : SplatPalette.Paper, 4f, Ui.Circle);
            Ui.Anchored(dot.rectTransform, new Vector2(x, 0.5f), new Vector2(x, 0.5f), new Vector2(-DotUnits / 2f, -DotUnits / 2f), new Vector2(DotUnits / 2f, DotUnits / 2f));
        }
    }

    private void PaintPicture()
    {
        switch (_page)
        {
            case 0:
                Card(0.16f, 0.48f, BlobbityPattern.Row, OrdinaryCatalog.Purple);
                Card(0.52f, 0.84f, BlobbityPattern.L, OrdinaryCatalog.Blue);
                break;
            case 1:
                Tile(0.06f, OrdinaryCatalog.Red, OrdinaryCatalog.Blue);
                var spot = Ui.Image("Spot", _picture, Color.white, Ui.LegalSpot);
                Square(spot.rectTransform, 0.51f);
                break;
            case 2:
                Card(0.06f, 0.32f, BlobbityPattern.Row, OrdinaryCatalog.Red);
                Card(0.37f, 0.63f, BlobbityPattern.Square, OrdinaryCatalog.Green);
                Card(0.68f, 0.94f, BlobbityPattern.L, OrdinaryCatalog.Blue);
                break;
            case 3:
                var critter = Ui.Rect("Critter", _picture);
                Ui.Anchored(critter, new Vector2(0.10f, 0.2f), new Vector2(0.45f, 0.8f), Vector2.zero, Vector2.zero);
                CritterPainter.PaintFitted(critter, 0);
                Card(0.55f, 0.85f, BlobbityPattern.Square, OrdinaryCatalog.Red);
                break;
            case 4:
                Badge(0.05f, OrdinaryCatalog.Rotate, "rules.rotate");
                Badge(0.37f, OrdinaryCatalog.Stack, "rules.stack");
                Badge(0.69f, OrdinaryCatalog.Bounce, "rules.bounce");
                break;
            default:
                for (var seat = 0; seat < 4; seat++)
                {
                    var slot = Ui.Rect("Critter" + seat, _picture);
                    Ui.Anchored(slot, new Vector2(0.02f + (seat * 0.245f), 0.25f), new Vector2(0.24f + (seat * 0.245f), 0.75f), Vector2.zero, Vector2.zero);
                    CritterPainter.PaintFitted(slot, seat);
                }

                break;
        }
    }

    private void Card(float minX, float maxX, BlobbityPattern pattern, ColorId color)
    {
        var slot = Ui.Rect("Card" + pattern, _picture);
        Ui.Anchored(slot, new Vector2(minX, 0f), new Vector2(maxX, 1f), Vector2.zero, Vector2.zero);
        BlobbityCardPainter.Paint(slot, new BlobbityCard(new BlobbityId("rules-" + pattern), pattern, color));
    }

    // A 2 x 2 tile with no power, its left edge at minX: three colours and a wild cell.
    private void Tile(float minX, ColorId first, ColorId second)
    {
        var block = Ui.Rect("Tile", _picture);
        Square(block, minX);
        var cells = new[,] { { Cell.Color(first), Cell.Wild() }, { Cell.Color(second), Cell.Color(OrdinaryCatalog.Green) } };
        TilePainter.Paint(block, "rules-tile", (x, y) => cells[x, y], 0);
    }

    private void Badge(float minX, SymbolId power, string nameKey)
    {
        var width = BadgeWidth;
        var badge = Ui.Rect("Badge" + power.Value, _picture);
        var side = width * _picture.rect.width;
        Ui.Anchored(badge, new Vector2(minX + (width / 2f), 0.62f), new Vector2(minX + (width / 2f), 0.62f), new Vector2(-side / 2f, -side / 2f), new Vector2(side / 2f, side / 2f));
        PowerBadge.Paint(badge, power);
        var label = Ui.Label("Name" + power.Value, _picture, 40, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.SemiBold);
        Ui.Anchored(label.rectTransform, new Vector2(minX, 0.05f), new Vector2(minX + width, 0.25f), Vector2.zero, Vector2.zero);
        label.text = Lang.Get(nameKey);
    }

    // A square four fifths as tall as the picture, its left edge at minX of the picture's width, sized through sizeDelta as the tile painter reads it.
    private void Square(RectTransform rect, float minX)
    {
        var side = _picture.rect.height * 0.8f;
        var left = minX * _picture.rect.width;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(left, 0f);
        rect.sizeDelta = new Vector2(side, side);
    }

    // A band of the face: between two fractions of its width, height units tall, top units below its top edge.
    private static void Top(RectTransform rect, float minX, float maxX, float top, float height) =>
        Ui.Anchored(rect, new Vector2(minX, 1f), new Vector2(maxX, 1f), new Vector2(0f, -(top + height)), new Vector2(0f, -top));

    // The bottom row: one button tall, its bottom edge EdgeUnits above the face's.
    private static void Bottom(RectTransform rect, float minX, float maxX) =>
        Ui.Anchored(rect, new Vector2(minX, 0f), new Vector2(maxX, 0f), new Vector2(0f, EdgeUnits), new Vector2(0f, EdgeUnits + ButtonUnits));
}
}
