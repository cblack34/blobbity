namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.UI;

// Offered at launch when a game was left unfinished: Resume it, or start a New game. A tap on the dim does nothing; one of the two has to be chosen.
internal sealed class ResumePanel
{
    private const float PanelHeightUnits = 420f;

    private readonly RectTransform _root;

    public event Action Resumed;

    public event Action NewGameChosen;

    public ResumePanel(RectTransform parent)
    {
        _root = Ui.Rect("ResumePanel", parent);
        Ui.Stretch(_root);
        var (_, panel) = Ui.ModalPanel(_root, 0.06f, PanelHeightUnits);
        panel.raycastTarget = true;
        var face = Ui.ToyFace(panel);

        var title = Ui.Label("Title", face, 64, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.ExtraBold);
        Ui.Anchored(title.rectTransform, new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);
        title.text = Lang.Get("resume.title");

        var fresh = Ui.Button("NewGame", face, Lang.Get("resume.new"), SplatPalette.Paper);
        Ui.Anchored(fresh.GetComponent<RectTransform>(), new Vector2(0.06f, 0.12f), new Vector2(0.48f, 0.45f), Vector2.zero, Vector2.zero);
        fresh.onClick.AddListener(() =>
        {
            Hide();
            NewGameChosen?.Invoke();
        });
        var resume = Ui.Button("Resume", face, Lang.Get("resume.resume"), SplatPalette.Paper);
        Ui.Anchored(resume.GetComponent<RectTransform>(), new Vector2(0.52f, 0.12f), new Vector2(0.94f, 0.45f), Vector2.zero, Vector2.zero);
        resume.onClick.AddListener(() =>
        {
            Hide();
            Resumed?.Invoke();
        });
        Hide();
    }

    public bool IsOpen => _root.gameObject.activeSelf;

    public void Show() => _root.gameObject.SetActive(true);

    public void Hide() => _root.gameObject.SetActive(false);
}
}
