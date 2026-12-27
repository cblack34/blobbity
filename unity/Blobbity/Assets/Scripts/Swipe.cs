namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Reports a sideways swipe across this rect: -1 for a swipe left (to the next page), +1 for a swipe right (back).
// Drags that start on a button inside it reach here too, since buttons take taps, not drags.
internal sealed class Swipe : MonoBehaviour, IDragHandler, IEndDragHandler
{
    // A swipe must cross this share of the screen's width, and move more across than up or down.
    private const float MinimumShare = 0.08f;

    public event Action<int> Swiped;

    // Unity sends the end of a drag only to a handler of the drag itself, so this stays though it does nothing.
    public void OnDrag(PointerEventData eventData)
    {
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        var moved = eventData.position - eventData.pressPosition;
        if (Mathf.Abs(moved.x) >= MinimumShare * Screen.width && Mathf.Abs(moved.x) > Mathf.Abs(moved.y))
        {
            Swiped?.Invoke(moved.x < 0f ? -1 : 1);
        }
    }
}
}
