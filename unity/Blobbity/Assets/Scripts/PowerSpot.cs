namespace Blobbity.Player
{

using Blobbity.Rules;
using UnityEngine;

// Where a power's cell on the drawn tile, or its slot on the power bar, sits on screen, as the world corners of its rect, taken when the splash is queued so it holds no UI object.
internal readonly struct PowerSpot
{
    public PowerSpot(SymbolId power, Vector3 min, Vector3 max)
    {
        Power = power;
        Min = min;
        Max = max;
    }

    public static PowerSpot Of(SymbolId power, RectTransform rect)
    {
        Canvas.ForceUpdateCanvases();
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return new PowerSpot(power, corners[0], corners[2]);
    }

    public SymbolId Power { get; }

    public Vector3 Min { get; }

    public Vector3 Max { get; }
}
}
