using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Sets the iOS and Android app icons from Assets/Art/Icons, which art/export.sh writes. Run it after an icon changes:
// unity run unity/Blobbity -- -executeMethod AppIcons.Apply -quit
public static class AppIcons
{
    private const string Folder = "Assets/Art/Icons/";

    public static void Apply()
    {
        var icon = Load("AppIcon", opaque: true);
        var background = Load("AppIconBackground");
        var foreground = Load("AppIconForeground");

        // A slot that takes one layer gets the square icon; an Android adaptive slot takes the background and foreground layers.
        Set(NamedBuildTarget.iOS, icon, new[] { icon });
        Set(NamedBuildTarget.Android, icon, new[] { background, foreground });
        AssetDatabase.SaveAssets();
    }

    private static void Set(NamedBuildTarget target, Texture2D icon, Texture2D[] layers)
    {
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var slot in icons)
            {
                slot.SetTextures(slot.maxLayerCount == 1 ? new[] { icon } : layers);
            }

            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }
    }

    // Apple wants the icon opaque, so that one imports with no alpha channel.
    private static Texture2D Load(string name, bool opaque = false)
    {
        var path = Folder + name + ".png";
        AssetDatabase.ImportAsset(path);
        if (opaque && AssetImporter.GetAtPath(path) is TextureImporter importer && importer.alphaSource != TextureImporterAlphaSource.None)
        {
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new InvalidOperationException("Missing " + path + ". Run art/export.sh first.");
    }
}
