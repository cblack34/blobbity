namespace Blobbity.Player.Tests
{

using Blobbity.Player;
using Blobbity.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class PowerBadgePlayModeTests
{
    private GameObject _root;

    [SetUp]
    public void SetUp() => _root = new GameObject("Badge", typeof(RectTransform));

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    private Transform Painted(SymbolId power, bool spent = false)
    {
        PowerBadge.Paint((RectTransform)_root.transform, power, spent);
        return _root.transform.Find("Rim/Face");
    }

    [Test]
    public void EachPower_ShowsItsOwnIconUntinted_AndAnUnknownOneItsInitial()
    {
        foreach (var (power, icon) in new[] { (OrdinaryCatalog.Rotate, Ui.PowerRotate), (OrdinaryCatalog.Stack, Ui.PowerStack), (OrdinaryCatalog.Bounce, Ui.PowerBounce) })
        {
            var art = Painted(power).Find("Icon").GetComponent<Image>();
            Assert.That(art.sprite, Is.SameAs(icon), power.Value);
            Assert.That(art.color, Is.EqualTo(Color.white), power.Value + " keeps its baked colours");
            Object.DestroyImmediate(_root.transform.GetChild(0).gameObject);
        }

        var face = Painted(new SymbolId("wobble"));
        Assert.That(face.Find("Icon"), Is.Null);
        Assert.That(face.Find("Mark").GetComponent<Text>().text, Is.EqualTo("W"));
    }

    [Test]
    public void ASpentBadge_TurnsGray_AndKeepsItsIcon()
    {
        var face = Painted(OrdinaryCatalog.Stack, spent: true);
        Assert.That(face.GetComponent<Image>().color, Is.EqualTo(SplatPalette.Gray));
        Assert.That(face.Find("Icon").GetComponent<Image>().sprite, Is.SameAs(Ui.PowerStack));
    }
}
}
