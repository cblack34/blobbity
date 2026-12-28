namespace Blobbity.Player
{

using System.Collections.Generic;
using System.Linq;
using Blobbity.App;
using Blobbity.Rules;
using UnityEngine;
using UnityEngine.UI;

// A fixed row of the three powers in the turn tray. A power is lit while the drawn tile gives it, it is unused and its splash has landed, and dimmed otherwise.
// Display only: it takes no taps.
internal sealed class PowerBar
{
    public const string SlotPrefix = "PowerSlot_";
    public const string BadgeName = "PowerBadge";

    private const float DimmedAlpha = 0.4f;

    // A slot's share of its third of the bar kept clear around the badge.
    private const float SlotInset = 0.06f;

    private static readonly SymbolId[] Powers = { OrdinaryCatalog.Rotate, OrdinaryCatalog.Stack, OrdinaryCatalog.Bounce };

    private readonly Dictionary<SymbolId, RectTransform> _badges = new();

    public PowerBar(RectTransform area)
    {
        for (var i = 0; i < Powers.Length; i++)
        {
            var slot = Ui.Rect(SlotPrefix + Powers[i].Value, area);
            Ui.Anchored(slot, new Vector2(i / (float)Powers.Length, 0f), new Vector2((i + 1) / (float)Powers.Length, 1f), Vector2.zero, Vector2.zero);
            var badge = Ui.Rect(BadgeName, slot);
            Ui.Anchored(badge, new Vector2(SlotInset, SlotInset), new Vector2(1f - SlotInset, 1f - SlotInset), Vector2.zero, Vector2.zero);
            var fit = badge.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            badge.gameObject.AddComponent<CanvasGroup>();
            _badges[Powers[i]] = badge;
        }
    }

    // inFlight holds the powers whose splash is still on its way to the bar.
    public void Paint(SeatView view, IReadOnlyCollection<SymbolId> inFlight)
    {
        foreach (var power in Powers)
        {
            var badge = _badges[power];
            var lit = !inFlight.Contains(power) && IsLit(view, power);
            Ui.Clear(badge);
            PowerBadge.Paint(badge, power, spent: !lit);
            badge.GetComponent<CanvasGroup>().alpha = lit ? 1f : DimmedAlpha;
        }
    }

    // Where the power's slot sits on screen, as the world corners of its badge, for a splash to land on.
    public PowerSpot SpotOf(SymbolId power)
    {
        return PowerSpot.Of(power, _badges[power]);
    }

    // The drawn tile shows the power and it is not spent. RemainingUses has no entry for Stack, so the tile alone decides it.
    private static bool IsLit(SeatView view, SymbolId power)
    {
        if (view.PendingMatchTile is not { } tile || !view.PowersInPlay.Contains(power) || !HasPower(tile, power))
        {
            return false;
        }

        foreach (var charge in view.RemainingUses)
        {
            if (charge.Power.Equals(power))
            {
                return charge.Remaining > 0;
            }
        }

        return true;
    }

    private static bool HasPower(Tile tile, SymbolId power)
    {
        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 2; x++)
            {
                if (tile.Local(x, y).TryGetSymbol(out var symbol) && symbol.Equals(power))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
}
