namespace Blobbity.Player
{

using System;
using System.IO;
using UnityEngine;

// A small text file kept on the device between launches, under the app's own data folder.
internal static class DeviceFile
{
    // Null when there is no file or it cannot be read.
    public static string Read(string name)
    {
        try
        {
            return File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // A failed write is logged, not thrown, so a full or locked disk never stops play.
    public static void Write(string name, string text)
    {
        try
        {
            File.WriteAllText(PathOf(name), text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not save " + name + ": " + ex.Message);
        }
    }

    public static void Delete(string name)
    {
        try
        {
            File.Delete(PathOf(name));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not delete " + name + ": " + ex.Message);
        }
    }

    private static string PathOf(string name) => Path.Combine(Application.persistentDataPath, name);
}
}
