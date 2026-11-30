using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace NarakaOptimizer.Services;

/// <summary>
/// Editor para boot.config (formato clave=valor, no JSON). Solo permite un conjunto reducido
/// de claves de motor que ya existen en el archivo del juego; cualquier otra queda bloqueada.
/// Las ediciones son a nivel de texto para conservar el orden, los saltos de línea y el resto de claves.
/// </summary>
internal static class BootConfigEditor
{
    /// <summary>
    /// Únicas claves que este optimizador puede escribir. boot.config no está documentado y
    /// sus valores cambian entre versiones de Unity, así que no se inventan claves nuevas.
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
            throw new InvalidOperationException($"La clave de boot.config '{key}' no está permitida.");
        }
    }

    private static void RequireExactlyOne(string text, string key)
    {
        var count = Regex.Matches(text, LinePattern(key), RegexOptions.Multiline | RegexOptions.CultureInvariant).Count;
        if (count == 0)
        {
            throw new InvalidDataException($"No se encontró la clave '{key}' en boot.config.");
        }

        if (count > 1)
        {
            throw new InvalidDataException($"La clave '{key}' aparece {count} veces en boot.config; " +
                                           "no se puede modificar de forma segura.");
        }
    }
}
