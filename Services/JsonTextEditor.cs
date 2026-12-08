using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NarakaOptimizer.Services;

/// <summary>
/// Edits JSON config files at text level: changes only the requested value and leaves the rest
/// of the file (keys, order, formatting, comments) exactly as-is.
/// </summary>
internal static class JsonTextEditor
{
    private const string NumberLiteral = @"-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?";

    /// <summary>
    /// Keys this optimizer must NEVER write. None provide competitive advantage; they are
    /// explicitly blocked so a future catalog change cannot reach them.
    /// </summary>
    public static readonly HashSet<string> ProtectedKeys = new(StringComparer.Ordinal)
    {
        "characterAdditionalPhysics1", // character physics = competitive advantage
        "frameRateLimit",
        "reflexMode",
        "antiLag2Enabled",
        "vSyncCount",
        "renderScale",
        "serverId",
        "login_md5"
    };

    public static void EnsureValidJson(string text, string path)
    {
        try
        {
            using var _ = JsonDocument.Parse(text);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(I18n.T(
                $"El archivo {path} no es JSON válido: {ex.Message}",
                $"File {path} is not valid JSON: {ex.Message}"));
        }
    }

    public static int CountKey(string text, string key)
    {
        var pattern = $"\"{Regex.Escape(key)}\"\\s*:";
        return Regex.Matches(text, pattern, RegexOptions.CultureInvariant).Count;
    }

    public static long? ReadInteger(string text, string key)
    {
        var match = Regex.Match(text, NumberPattern(key), RegexOptions.CultureInvariant);
        return match.Success && long.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    public static bool? ReadBoolean(string text, string key)
    {
        var pattern = $"(\"{Regex.Escape(key)}\"\\s*:\\s*)(true|false)";
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        return match.Groups[2].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    public static List<double> ReadNumbers(string text, string key)
    {
        return Regex.Matches(text, NumberPattern(key), RegexOptions.CultureInvariant)
            .Select(m => double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0d)
            .ToList();
    }

    public static string SetInteger(string text, string key, long value)
    {
        Guard(key);
        RequireExactlyOne(text, key);
        return Regex.Replace(text, NumberPattern(key),
            m => m.Groups[1].Value + value.ToString(CultureInfo.InvariantCulture),
            RegexOptions.CultureInvariant);
    }

    public static string SetBoolean(string text, string key, bool value)
    {
        Guard(key);
        RequireExactlyOne(text, key);

        var pattern = $"(\"{Regex.Escape(key)}\"\\s*:\\s*)(true|false)";
        if (!Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            throw new InvalidDataException(I18n.T(
                $"No se encontró una clave booleana '{key}'.",
                $"Boolean key '{key}' was not found."));
        }

        return Regex.Replace(text, pattern,
            m => m.Groups[1].Value + (value ? "true" : "false"),
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public static string ScaleNumbers(string text, string key, double factor)
    {
        Guard(key);
        if (CountKey(text, key) == 0)
        {
            throw new InvalidDataException(I18n.T(
                $"No se encontró la clave numérica '{key}'.",
                $"Numeric key '{key}' was not found."));
        }

        return Regex.Replace(text, NumberPattern(key), m =>
        {
            if (!double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var original))
            {
                return m.Value;
            }

            var scaled = Math.Round(original * factor, 3);
            return m.Groups[1].Value + scaled.ToString("0.###", CultureInfo.InvariantCulture);
        }, RegexOptions.CultureInvariant);
    }

    private static string NumberPattern(string key) =>
        $"(\"{Regex.Escape(key)}\"\\s*:\\s*)({NumberLiteral})";

    private static void Guard(string key)
    {
        if (ProtectedKeys.Contains(key))
        {
            throw new InvalidOperationException(I18n.T(
                $"La clave '{key}' está protegida y no puede ser modificada.",
                $"Key '{key}' is protected and cannot be modified."));
        }
    }

    private static void RequireExactlyOne(string text, string key)
    {
        var count = CountKey(text, key);
        if (count == 0)
        {
            throw new InvalidDataException(I18n.T(
                $"No se encontró la clave '{key}' en el archivo de configuración.",
                $"Key '{key}' was not found in the configuration file."));
        }

        if (count > 1)
        {
            throw new InvalidDataException(I18n.T(
                $"La clave '{key}' aparece {count} veces; se requiere una única coincidencia.",
                $"Key '{key}' appears {count} times; a single match is required."));
        }
    }
}
