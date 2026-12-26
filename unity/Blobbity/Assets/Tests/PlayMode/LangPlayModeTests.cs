namespace Blobbity.Player.Tests
{

using System.Collections.Generic;
using Blobbity.Player;
using NUnit.Framework;

public class LangPlayModeTests
{
    [Test]
    public void ALineFillsItsNames_ACountPicksOneOrOther_AndAMissingLineSaysWhichKey()
    {
        Assert.That(Lang.Get("heading.turn", ("seat", "Seat 2")), Is.EqualTo("Seat 2’s turn!"));
        Assert.That(Lang.Count("result.claims", 1), Is.EqualTo("1 claim"));
        Assert.That(Lang.Count("result.claims", 0), Is.EqualTo("0 claims"));
        Assert.That(Lang.Count("result.claims", 3), Is.EqualTo("3 claims"));
        Assert.That(() => Lang.Get("no.such.line"), Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("no.such.line"));
    }
}
}
