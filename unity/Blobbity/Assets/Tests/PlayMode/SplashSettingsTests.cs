namespace Blobbity.Player.Tests
{

using System.Linq;
using Blobbity.Player;
using NUnit.Framework;
using UnityEditor;

// The launch splash shows the wordmark on the brand background, with no Unity logo.
public class SplashSettingsTests
{
    [Test]
    public void SplashShowsTheWordmarkOnThePageColourWithoutTheUnityLogo()
    {
        Assert.IsTrue(PlayerSettings.SplashScreen.show);
        Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);
        Assert.AreEqual(SplatPalette.Background, PlayerSettings.SplashScreen.backgroundColor);
        Assert.AreEqual(new[] { "Wordmark" }, PlayerSettings.SplashScreen.logos.Select(l => l.logo.name).ToArray());
    }
}

}
