namespace Blobbity.Player
{

using UnityEngine;
using UnityEngine.UI;

// A seat's critter, the Blobbity blob: the project's own splat tinted by seat order, with two googly eyes. slot should be square.
// The eyes follow the blob construction in docs/brand/guide.md, which art/app-icon.svg draws too, as fractions of the slot's width
// (x across, y up from the bottom).
internal static class CritterPainter
{
    private const float LeftEyeX = 0.374f;
    private const float RightEyeX = 0.626f;
    private const float EyeCentreY = 0.571f;
    private const float EyeRadius = 0.148f;

    // Fits the critter, as large as it can be and square, inside a slot of any shape.
    public static void PaintFitted(RectTransform slot, int seatIndex)
    {
        var critter = Ui.Rect("Critter", slot);
        Ui.Stretch(critter);
        var fit = critter.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1f;
        Paint(critter, seatIndex);
    }

    public static void Paint(RectTransform slot, int seatIndex)
    {
        CellPainter.Splat(slot, SplatPalette.CritterOf(seatIndex), Vector2.zero, Vector2.one, 0f, 0f);
        PaintEye(slot, LeftEyeX);
        PaintEye(slot, RightEyeX);
    }

    // A dark rim, a white ball 0.74 of it, and a pupil half the ball, looking down and to the right.
    private static void PaintEye(RectTransform slot, float centreX)
    {
        var rim = Ui.Image("EyeRim", slot, SplatPalette.Ink, Ui.Circle);
        Ui.Anchored(rim.rectTransform, new Vector2(centreX - EyeRadius, EyeCentreY - EyeRadius), new Vector2(centreX + EyeRadius, EyeCentreY + EyeRadius), Vector2.zero, Vector2.zero);
        var ball = Ui.Image("Eye", rim.transform, Color.white, Ui.Circle);
        Ui.Anchored(ball.rectTransform, new Vector2(0.13f, 0.13f), new Vector2(0.87f, 0.87f), Vector2.zero, Vector2.zero);
        var pupil = Ui.Image("Pupil", ball.transform, SplatPalette.Ink, Ui.Circle);
        Ui.Anchored(pupil.rectTransform, new Vector2(0.39f, 0.07f), new Vector2(0.89f, 0.57f), Vector2.zero, Vector2.zero);
    }
}
}
