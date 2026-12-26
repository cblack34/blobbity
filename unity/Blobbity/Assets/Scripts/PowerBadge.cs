namespace Blobbity.Player
{

using System.Collections.Generic;
using Blobbity.Rules;
using UnityEngine;

// A power's badge, on a tile cell: a coloured disc with an ink rim and the power's icon, a small 2 x 2 tile doing the power's action
// (rotate yellow, a turned tile in an arrow; stack blue, one tile on another; bounce lilac, a tile with an up arrow).
internal static class PowerBadge
{
    private readonly struct Look
    {
        public Look(Color fill, Sprite icon)
        {
            Fill = fill;
            Icon = icon;
        }

        public Color Fill { get; }

        // Null for a power with no icon, which shows its initial.
        public Sprite Icon { get; }
    }

    // Each power's look, in one place. A symbol with no entry gets a neutral gray badge showing its initial.
    private static readonly Dictionary<string, Look> Looks = new()
    {
        [OrdinaryCatalog.Rotate.Value] = new Look(SplatPalette.RotateBadge, Ui.PowerRotate),
        [OrdinaryCatalog.Stack.Value] = new Look(SplatPalette.StackBadge, Ui.PowerStack),
        [OrdinaryCatalog.Bounce.Value] = new Look(SplatPalette.BounceBadge, Ui.PowerBounce),
    };

    private static readonly Look Neutral = new(SplatPalette.Gray, null);

    // The rim's share of the badge's width on each side.
    private const float RimFraction = 0.07f;

    private static Color FillOf(SymbolId power) => LookOf(power).Fill;

    // Draws the whole badge filling parent, which should be square. A spent one has a gray face.
    public static void Paint(RectTransform parent, SymbolId power, bool spent = false)
    {
        var rim = Ui.Image("Rim", parent, SplatPalette.Ink, Ui.Circle);
        Ui.Stretch(rim.rectTransform);
        var face = Ui.Image("Face", rim.transform, spent ? SplatPalette.Gray : FillOf(power), Ui.Circle);
        Ui.Anchored(face.rectTransform, new Vector2(RimFraction, RimFraction), new Vector2(1f - RimFraction, 1f - RimFraction), Vector2.zero, Vector2.zero);
        PaintMark(face.rectTransform, power);
    }

    // The power's icon on its own, filling face: its art, or for a power with none its initial in ink.
    // The preview strip's turn button draws the rotate icon with it.
    public static void PaintMark(RectTransform face, SymbolId power)
    {
        if (LookOf(power).Icon is { } icon)
        {
            var art = Ui.Image("Icon", face, Color.white, icon);
            art.preserveAspect = true;
            Ui.Stretch(art.rectTransform);
            return;
        }

        var letter = Ui.Label("Mark", face, 40, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.ExtraBold);
        letter.resizeTextForBestFit = true;
        letter.resizeTextMinSize = 1;
        letter.resizeTextMaxSize = 200;
        Ui.Stretch(letter.rectTransform);
        letter.text = power.Value.Substring(0, 1).ToUpperInvariant();
    }

    private static Look LookOf(SymbolId power) => Looks.TryGetValue(power.Value, out var look) ? look : Neutral;
}
}
