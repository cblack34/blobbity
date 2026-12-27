namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.UI;

// Asks before a game is thrown away. Keep playing, or a tap on the dim, closes it; Quit raises Quit.
internal sealed class QuitPanel
{
    private const float PanelHeightUnits = 420f;
    private const float OutlineUnits = 8f;
    private const float DropUnits = 14f;

    private readonly RectTransform _root;

    public event Action Quit;

    public QuitPanel(RectTransform play)
    {
        _root = Ui.Rect("QuitPanel", play);
        Ui.Stretch(_root);
        var dim = Ui.Tappable(Ui.Image("Dim", _root, SplatPalette.Overlay));
        Ui.Stretch(dim.GetComponent<RectTransform>());
        dim.onClick.AddListener(Hide);

        var panel = Ui.Toy("Panel", _root, SplatPalette.Paper, Ui.Rounded, OutlineUnits, DropUnits);
        // Catches taps inside the panel, so only the dim around it closes the confirm.
        panel.raycastTarget = true;
        var rect = panel.rectTransform;
        rect.anchorMin = new Vector2(0.06f, 0.5f);
        rect.anchorMax = new Vector2(0.94f, 0.5f);
        rect.offsetMin = new Vector2(0f, -PanelHeightUnits / 2f);
        rect.offsetMax = new Vector2(0f, PanelHeightUnits / 2f);
        var face = Ui.ToyFace(panel);

        var title = Ui.Label("Title", face, 64, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.ExtraBold);
        Ui.Anchored(title.rectTransform, new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);
        title.text = Lang.Get("quit.title");

        var keep = Ui.Button("KeepPlaying", face, Lang.Get("quit.keep"), SplatPalette.Paper);
        Ui.Anchored(keep.GetComponent<RectTransform>(), new Vector2(0.06f, 0.12f), new Vector2(0.48f, 0.45f), Vector2.zero, Vector2.zero);
        keep.onClick.AddListener(Hide);
        var quit = Ui.Button("ConfirmQuit", face, Lang.Get("quit.confirm"), SplatPalette.Paper);
        Ui.Anchored(quit.GetComponent<RectTransform>(), new Vector2(0.52f, 0.12f), new Vector2(0.94f, 0.45f), Vector2.zero, Vector2.zero);
        quit.onClick.AddListener(() =>
        {
            Hide();
            Quit?.Invoke();
        });
        Hide();
    }

    public void Show() => _root.gameObject.SetActive(true);

    private void Hide() => _root.gameObject.SetActive(false);
}
}
