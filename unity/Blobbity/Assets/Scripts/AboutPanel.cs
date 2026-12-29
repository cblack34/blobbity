namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.UI;

// The app's name and version, who made it, the font licence and the privacy policy link, over a dimmed screen. Close, a tap on the dim, or Back closes it.
internal sealed class AboutPanel
{
    private const float PanelHeightUnits = 1010f;
    private const float PaddingUnits = 40f;
    private const float TitleUnits = 110f;
    private const float SectionGapUnits = 30f;
    private const float NameUnits = 80f;
    private const float VersionUnits = 60f;
    private const float CreditUnits = 80f;
    private const float LicenceUnits = 200f;
    private const float ButtonUnits = 120f;

    private const string PrivacyUrl = "https://cblack34.github.io/blobbity-site/privacy.html";

    // Replaced in tests, so tapping the link does not open a browser.
    internal static Action<string> OpenUrl = Application.OpenURL;

    private readonly RectTransform _root;

    public AboutPanel(RectTransform parent)
    {
        _root = Ui.Rect("AboutPanel", parent);
        Ui.Stretch(_root);
        var (dim, panel) = Ui.ModalPanel(_root, 0.06f, PanelHeightUnits);
        dim.onClick.AddListener(Hide);
        // Catches taps inside the panel, so only the dim around it closes it.
        panel.raycastTarget = true;
        var face = Ui.ToyFace(panel);

        var top = PaddingUnits;
        AddText(face, "AboutTitle", Lang.Get("about.title"), 64, FontWeight.ExtraBold, top, TitleUnits);
        top += TitleUnits + SectionGapUnits;
        AddText(face, "AboutName", Lang.Get("about.name"), 56, FontWeight.ExtraBold, top, NameUnits);
        top += NameUnits;
        AddText(face, "AboutVersion", Lang.Get("about.version", ("version", Application.version)), 40, FontWeight.SemiBold, top, VersionUnits);
        top += VersionUnits + SectionGapUnits;
        AddText(face, "AboutCredit", Lang.Get("about.design"), 36, FontWeight.Regular, top, CreditUnits);
        top += CreditUnits;

        AddText(face, "AboutLicence", Lang.Get("about.fonts"), 36, FontWeight.Regular, top, LicenceUnits);
        top += LicenceUnits + SectionGapUnits;

        var privacy = Ui.Button("AboutPrivacy", face, Lang.Get("about.privacy"), SplatPalette.Paper);
        Ui.Band(privacy.GetComponent<RectTransform>(), 0.08f, 0.92f, top, ButtonUnits);
        privacy.onClick.AddListener(() => OpenUrl(PrivacyUrl));
        top += ButtonUnits + SectionGapUnits;

        var close = Ui.Button("AboutClose", face, Lang.Get("about.close"), SplatPalette.Paper);
        Ui.Band(close.GetComponent<RectTransform>(), 0.08f, 0.92f, top, ButtonUnits);
        close.onClick.AddListener(Hide);
        Hide();
    }

    public bool IsOpen => _root.gameObject.activeSelf;

    public void Show()
    {
        _root.SetAsLastSibling();
        _root.gameObject.SetActive(true);
    }

    public void Hide() => _root.gameObject.SetActive(false);

    private static void AddText(Transform face, string name, string text, int size, FontWeight weight, float top, float height)
    {
        var label = Ui.Label(name, face, size, SplatPalette.Ink, TextAnchor.UpperCenter, weight);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        Ui.Band(label.rectTransform, 0.07f, 0.93f, top, height);
        label.text = text;
    }
}
}
