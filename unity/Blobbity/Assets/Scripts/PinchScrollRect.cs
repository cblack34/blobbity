namespace Blobbity.Player
{

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The board's scroll view, which also pinches: while two fingers that came down on it are down they zoom instead of
// dragging, and when one lifts the other drags afresh from where the board now is.
internal sealed class PinchScrollRect : ScrollRect
{
    // The fingers' distance apart last frame, while pinching.
    private float? _spread;

    // The pointer the drag follows: a pinch ends the drag, and a drag by another finger starts a new one.
    private int? _dragger;

    // The fingers down that came down on the board, the ones already judged, and the ones down this frame.
    private readonly HashSet<int> _onBoard = new HashSet<int>();
    private readonly HashSet<int> _seen = new HashSet<int>();
    private readonly HashSet<int> _pressed = new HashSet<int>();
    private readonly List<RaycastResult> _hits = new List<RaycastResult>();

    // From a pinch until the frame after its fingers have all lifted: a finger that held still through the pinch lifts without a tap.
    public bool TapsHeld { get; private set; }

    private bool _allUpLastFrame;

    // How much bigger the fingers' spread got, and their midpoint in the viewport's local space.
    public event Action<float, Vector2> Pinched;

    internal void Pinch(float factor, Vector2 viewportPoint) => Pinched?.Invoke(factor, viewportPoint);

    // A view hidden mid-gesture gets no end of it, so it starts the next one afresh.
    protected override void OnDisable()
    {
        _spread = null;
        _dragger = null;
        _onBoard.Clear();
        _seen.Clear();
        TapsHeld = false;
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
        if (TwoFingersOnBoard() is not { } fingers)
        {
            _spread = null;
            return;
        }

        var (a, b) = fingers;
        if (_spread == null)
        {
            TapsHeld = true;
            if (_dragger != null)
            {
                base.OnEndDrag(new PointerEventData(EventSystem.current));
                _dragger = null;
            }
        }
        else if (_spread > 0f)
        {
            Pinch(Vector2.Distance(a, b) / _spread.Value, ViewportPoint((a + b) / 2f));
        }

        _spread = Vector2.Distance(a, b);
    }

    // The screen positions of exactly two fingers down that both came down on the board, not on what covers it, or null.
    // Keeps track of which fingers came down on the board, and lets taps through again once every finger has been up a frame.
    private (Vector2, Vector2)? TwoFingersOnBoard()
    {
        if (Touchscreen.current is not { } screen)
        {
            return null;
        }

        Vector2? first = null;
        Vector2? second = null;
        var down = 0;
        var allOnBoard = true;
        _pressed.Clear();
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed)
            {
                continue;
            }

            // A slot a new finger reuses in the same update never reports a press edge, so each id is judged the first time it is seen down.
            var id = touch.touchId.ReadValue();
            _pressed.Add(id);
            var position = touch.position.ReadValue();
            // A new finger makes a new pair, which measures its spread afresh.
            if (_seen.Add(id))
            {
                _spread = null;
                if (LandsOnBoard(touch.startPosition.ReadValue()))
                {
                    _onBoard.Add(id);
                }
            }

            allOnBoard &= _onBoard.Contains(id);
            down++;
            if (first == null)
            {
                first = position;
            }
            else
            {
                second ??= position;
            }
        }

        _seen.IntersectWith(_pressed);
        _onBoard.IntersectWith(_pressed);
        if (_allUpLastFrame)
        {
            TapsHeld = false;
        }

        _allUpLastFrame = down == 0;

        return down == 2 && allOnBoard ? (first.Value, second.Value) : null;
    }

    // Whether the topmost thing under the screen point is part of the board.
    private bool LandsOnBoard(Vector2 screenPoint)
    {
        if (EventSystem.current is not { } events)
        {
            return false;
        }

        events.RaycastAll(new PointerEventData(events) { position = screenPoint }, _hits);
        return _hits.Count > 0 && _hits[0].gameObject.transform.IsChildOf(transform);
    }

    // The screen point in the viewport's local space.
    private Vector2 ViewportPoint(Vector2 screenPoint)
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        var eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, eye, out var local);
        return local;
    }
}
}
