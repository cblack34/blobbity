namespace Blobbity.Player
{

using System;
using System.Linq;

// The music playlist file Resources/Music/playlist.txt: one track folder name per line, in play order. Blank lines and lines starting with # are ignored.
internal static class Playlist
{
    public static string[] Parse(string text) =>
        text.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
            .ToArray();
}
}
