namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Reports the start and the end of a press on this object, which a Slider does not report: the end is a tap or the end of a drag, wherever the finger is lifted.
internal sealed class PressRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public event Action Pressed;

    public event Action Released;

    public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();

    public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();
}
}
