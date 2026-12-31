namespace Blobbity.Player
{

using System;
using System.Collections.Generic;
using UnityEngine;

// The words the player sees, from the language file Resources/Text/en.txt: one key = value per line, with each {name} filled in.
internal static class Lang
{
    private static Dictionary<string, string> _lines;

    public static string Get(string key, params (string Name, object Value)[] fills)
    {
        _lines ??= Load("en");
        if (!_lines.TryGetValue(key, out var line))
        {
            throw new KeyNotFoundException("The language file has no line '" + key + "'.");
        }

        foreach (var (name, value) in fills)
        {
            line = line.Replace("{" + name + "}", value.ToString());
        }

        return line;
    }

    public static bool Has(string key)
    {
        _lines ??= Load("en");
        return _lines.ContainsKey(key);
    }

    // The line for count as {count}: key.one for 1, key.other for any other number. That is English's plural rule; a language with more forms needs its own here.
    public static string Count(string key, int count) => Get(key + (count == 1 ? ".one" : ".other"), ("count", count));

    private static Dictionary<string, string> Load(string language)
    {
        var lines = new Dictionary<string, string>();
        var file = Resources.Load<TextAsset>("Text/" + language);
        if (file == null)
        {
            throw new InvalidOperationException("Missing language file Resources/Text/" + language + ".");
        }

        foreach (var raw in file.text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var equals = line.IndexOf('=');
            if (equals < 0)
            {
                throw new FormatException("The language file line '" + line + "' has no '='.");
            }

            var key = line.Substring(0, equals).Trim();
            if (lines.ContainsKey(key))
            {
                throw new FormatException("The language file has two lines for '" + key + "'.");
            }

            lines[key] = line.Substring(equals + 1).Trim();
        }

        return lines;
    }
}
}
