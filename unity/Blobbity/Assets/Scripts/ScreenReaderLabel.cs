namespace Blobbity.Player
{

using UnityEngine;

// What a screen reader says for the element this is on, when its on-screen caption would not do (or it has none). Selected marks a chosen choice, or the seat in play.
internal sealed class ScreenReaderLabel : MonoBehaviour
{
    public string Text;

    public bool Selected;

    public static ScreenReaderLabel Of(Component element)
    {
        var label = element.GetComponent<ScreenReaderLabel>();
        return label != null ? label : element.gameObject.AddComponent<ScreenReaderLabel>();
    }

    public static ScreenReaderLabel Set(Component element, string text)
    {
        var label = Of(element);
        label.Text = text;
        return label;
    }
}
}
