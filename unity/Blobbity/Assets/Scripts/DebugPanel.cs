namespace Blobbity.Player
{

using System;
using UnityEngine;
using UnityEngine.UI;

// The debug menu over a dimmed screen, opened by setup's Debug button in development builds only. It lists screens, each with a Back button; for now one, Haptics,
// with a button for each strength that fires it on the device at once, whatever the Haptics switch says. Back, a tap on the dim, or Escape closes it.
internal sealed class DebugPanel
{
    private const float PanelHeightUnits = 780f;
    private const float PaddingUnits = 40f;
    private const float TitleUnits = 110f;
    private const float SectionGapUnits = 30f;
    private const float ButtonUnits = 120f;
    private const float ButtonGapUnits = 20f;

    // Replaced in tests, to show the button on and off.
    internal static Func<bool> IsDebugBuild = () => Debug.isDebugBuild;

    // Puts the swapped check back; tests use it to leave nothing behind.
    internal static void Reset() => IsDebugBuild = () => Debug.isDebugBuild;

    private readonly RectTransform _root;
    private readonly RectTransform _menu;
    private readonly RectTransform _haptics;

    public DebugPanel(RectTransform parent)
    {
        _root = Ui.Rect("DebugPanel", parent);
        Ui.Stretch(_root);
        var (dim, panel) = Ui.ModalPanel(_root, 0.06f, PanelHeightUnits);
        dim.onClick.AddListener(Hide);
        // Catches taps inside the panel, so only the dim around it closes it.
        panel.raycastTarget = true;
        var face = Ui.ToyFace(panel);

        _menu = Ui.Rect("DebugMenu", face);
        Ui.Stretch(_menu);
        AddTitle(_menu, "DebugTitle", "debug.title");
        var top = PaddingUnits + TitleUnits + SectionGapUnits;
        AddButton(_menu, "DebugHaptics", "debug.haptics", top).onClick.AddListener(() => ShowPage(_haptics));
        AddButton(_menu, "DebugBack", "debug.back", top + ButtonUnits + SectionGapUnits).onClick.AddListener(Hide);

        _haptics = Ui.Rect("DebugHapticsPage", face);
        Ui.Stretch(_haptics);
        AddTitle(_haptics, "DebugHapticsTitle", "debug.haptics");
        top = PaddingUnits + TitleUnits + SectionGapUnits;
        foreach (var strength in new[] { HapticStrength.Light, HapticStrength.Strong, HapticStrength.Win })
        {
            var fired = strength;
            AddButton(_haptics, "Debug" + strength, "debug." + strength.ToString().ToLowerInvariant(), top).onClick.AddListener(() => Haptics.Device(fired));
            top += ButtonUnits + ButtonGapUnits;
        }

        AddButton(_haptics, "DebugHapticsBack", "debug.back", top).onClick.AddListener(() => ShowPage(_menu));
        Hide();
    }

    public bool IsOpen => _root.gameObject.activeSelf;

    public void Show()
    {
        ShowPage(_menu);
        _root.SetAsLastSibling();
        _root.gameObject.SetActive(true);
    }

    public void Hide() => _root.gameObject.SetActive(false);

    private void ShowPage(RectTransform page)
    {
        _menu.gameObject.SetActive(page == _menu);
        _haptics.gameObject.SetActive(page == _haptics);
    }

    private static void AddTitle(Transform page, string name, string key)
    {
        var title = Ui.Label(name, page, 64, SplatPalette.Ink, TextAnchor.MiddleCenter, FontWeight.ExtraBold);
        Ui.Band(title.rectTransform, 0.05f, 0.95f, PaddingUnits, TitleUnits);
        title.text = Lang.Get(key);
    }

    private static Button AddButton(Transform page, string name, string key, float top)
    {
        var button = Ui.Button(name, page, Lang.Get(key), SplatPalette.Paper);
        Ui.Band(button.GetComponent<RectTransform>(), 0.08f, 0.92f, top, ButtonUnits);
        return button;
    }
}
}
