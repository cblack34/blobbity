#if UNITY_EDITOR
namespace Blobbity.Player.Tests
{

using System.Linq;
using Blobbity.Player;
using NUnit.Framework;
using UnityEditor;

// The launch splash shows the wordmark on the brand background, with no Unity logo, and the iOS launch screen matches it.
public class SplashSettingsTests
{
    [Test]
    public void SplashShowsTheWordmarkOnThePageColourWithoutTheUnityLogo()
    {
        Assert.IsTrue(PlayerSettings.SplashScreen.show);
        Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);
        Assert.AreEqual(SplatPalette.Background, PlayerSettings.SplashScreen.backgroundColor);
        var logos = PlayerSettings.SplashScreen.logos;
        Assert.AreEqual(new[] { "Wordmark" }, logos.Select(l => l.logo.name).ToArray());
        Assert.AreEqual(2f, logos[0].duration);
    }

    [TestCase("iOSLaunchScreen", "iOSLaunchScreenPortrait")]
    [TestCase("iOSLaunchScreen", "iOSLaunchScreenLandscape")]
    [TestCase("iOSLaunchScreeniPad", "iOSLaunchScreeniPadImage")]
    public void IosLaunchScreenShowsTheWordmarkOnThePageColour(string prefix, string image)
    {
        var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
        Assert.AreEqual((int)iOSLaunchScreenType.ImageAndBackgroundRelative, settings.FindProperty(prefix + "Type").intValue);
        Assert.AreEqual(SplatPalette.Background, settings.FindProperty(prefix + "BackgroundColor").colorValue);
        Assert.AreEqual(60f, settings.FindProperty(prefix + "FillPct").floatValue);
        Assert.AreEqual("Wordmark", settings.FindProperty(image).objectReferenceValue.name);
    }
}

}
#endif
