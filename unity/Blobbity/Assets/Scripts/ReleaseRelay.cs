namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Reports the end of a press on this object, which a Slider does not: a tap or the end of a drag, wherever the finger is lifted.
internal sealed class ReleaseRelay : MonoBehaviour, IPointerUpHandler
{
    public event Action Released;

    public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();
}
}
