namespace Blobbity.Player
{

using Blobbity.Rules;
using UnityEngine;

// Where a power's badge sits or lands on screen, as the world corners of its rect, taken when the splash is queued so it holds no UI object.
internal readonly struct PowerSpot
{
    public PowerSpot(SymbolId power, Vector3 min, Vector3 max)
    {
        Power = power;
        Min = min;
        Max = max;
    }

    // inset is the share of the rect's width and height left clear on every side.
    public static PowerSpot Of(SymbolId power, RectTransform rect, float inset = 0f)
    {
        Canvas.ForceUpdateCanvases();
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var shrink = (corners[2] - corners[0]) * inset;
        return new PowerSpot(power, corners[0] + shrink, corners[2] - shrink);
    }

    public SymbolId Power { get; }

    public Vector3 Min { get; }

    public Vector3 Max { get; }
}
}
