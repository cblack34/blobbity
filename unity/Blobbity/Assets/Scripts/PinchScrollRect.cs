namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The board's scroll view, which also pinches: while two fingers that started on it are down they zoom instead of
// dragging, and when one lifts the other drags afresh from where the board now is.
internal sealed class PinchScrollRect : ScrollRect
{
    // The fingers' distance apart last frame, while pinching.
    private float? _spread;

    // The pointer the drag follows: a pinch ends the drag, and a drag by another finger starts a new one.
    private int? _dragger;

    // How much bigger the fingers' spread got, and their midpoint in the viewport's local space.
    public event Action<float, Vector2> Pinched;

    internal void Pinch(float factor, Vector2 viewportPoint) => Pinched?.Invoke(factor, viewportPoint);

    // A view hidden mid-gesture gets no end of it, so it starts the next one afresh.
    protected override void OnDisable()
    {
        _spread = null;
        _dragger = null;
        base.OnDisable();
    }

    public override void OnBeginDrag(PointerEventData eventData)
    {
        if (_spread != null || _dragger != null)
        {
            return;
        }

        _dragger = eventData.pointerId;
        base.OnBeginDrag(eventData);
    }

    public override void OnDrag(PointerEventData eventData)
    {
        if (_spread != null)
        {
            return;
        }

        if (_dragger != eventData.pointerId)
        {
            _dragger = eventData.pointerId;
            base.OnBeginDrag(eventData);
        }

        base.OnDrag(eventData);
    }

    public override void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != _dragger)
        {
            return;
        }

        _dragger = null;
        base.OnEndDrag(eventData);
    }

    private void Update()
    {
        if (TwoFingers() is not { } fingers)
        {
            _spread = null;
            return;
        }

        var (a, b) = fingers;
        if (_spread == null)
        {
            if (ViewportPoint(a) == null || ViewportPoint(b) == null)
            {
                return;
            }

            if (_dragger != null)
            {
                base.OnEndDrag(new PointerEventData(EventSystem.current));
                _dragger = null;
            }
        }
        else if (_spread > 0f && ViewportPoint((a + b) / 2f) is { } point)
        {
            Pinch(Vector2.Distance(a, b) / _spread.Value, point);
        }

        _spread = Vector2.Distance(a, b);
    }

    // The screen positions of exactly two fingers down, or null.
    private static (Vector2, Vector2)? TwoFingers()
    {
        if (Touchscreen.current is not { } screen)
        {
            return null;
        }

        Vector2? first = null;
        Vector2? second = null;
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed)
            {
                continue;
            }

            if (second != null)
            {
                return null;
            }

            var position = touch.position.ReadValue();
            if (first == null)
            {
                first = position;
            }
            else
            {
                second = position;
            }
        }

        return second == null ? null : (first.Value, second.Value);
    }

    // The screen point in the viewport's local space, or null when it is outside the viewport.
    private Vector2? ViewportPoint(Vector2 screenPoint)
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        var eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var area = (RectTransform)transform;
        return RectTransformUtility.RectangleContainsScreenPoint(area, screenPoint, eye)
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, eye, out var local)
            ? local
            : null;
    }
}
}
