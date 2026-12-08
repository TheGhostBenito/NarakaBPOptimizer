using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace NarakaOptimizer.Services;

/// <summary>
/// Editor for boot.config (key=value text, not JSON). Only a small set of existing engine keys
/// is allowed; anything else is blocked. Edits are text-level to preserve order, line endings and other keys.
/// </summary>
internal static class BootConfigEditor
{
    /// <summary>
    /// Only keys this optimizer may write. boot.config is undocumented and values vary across Unity versions,
    /// so no new keys are invented.
    /// </summary>
    private static readonly HashSet<string> AllowedKeys = new(StringComparer.Ordinal)
    {
        "customized-thread-max",
        "gc-max-time-slice",
        "gfx-enable-gfx-jobs",
        "gfx-enable-native-gfx-jobs"
    };

    public static string? ReadValue(string text, string key)
    {
        Guard(key);
        var matches = Regex.Matches(text, LinePattern(key), RegexOptions.Multiline | RegexOptions.CultureInvariant);
        return matches.Count == 0 ? null : matches[^1].Groups[2].Value.Trim();
    }

    public static string SetValue(string text, string key, string value)
    {
        Guard(key);
        RequireExactlyOne(text, key);
        return Regex.Replace(text, LinePattern(key),
            m => m.Groups[1].Value + value,
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
    }

    private static string LinePattern(string key) =>
        $@"^(\s*{Regex.Escape(key)}\s*=\s*)([^\r\n]*)";

    private static void Guard(string key)
    {
        if (!AllowedKeys.Contains(key))
        {
            throw new InvalidOperationException(I18n.T(
                $"La clave de boot.config '{key}' no está permitida.",
                $"boot.config key '{key}' is not allowed."));
        }
    }

    private static void RequireExactlyOne(string text, string key)
    {
        var count = Regex.Matches(text, LinePattern(key), RegexOptions.Multiline | RegexOptions.CultureInvariant).Count;
        if (count == 0)
        {
            throw new InvalidDataException(I18n.T(
                $"No se encontró la clave '{key}' en boot.config.",
                $"Key '{key}' was not found in boot.config."));
        }

        if (count > 1)
        {
            throw new InvalidDataException(I18n.T(
                $"La clave '{key}' aparece {count} veces en boot.config; no se puede modificar de forma segura.",
                $"Key '{key}' appears {count} times in boot.config; cannot be edited safely."));
        }
    }
}
