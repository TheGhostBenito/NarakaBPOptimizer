using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NarakaOptimizer.Services;

/// <summary>
/// Modifica archivos JSON de configuración a nivel de texto: cambia únicamente el valor solicitado
/// y deja el resto del archivo (claves, orden, formato, comentarios) exactamente igual.
/// </summary>
internal static class JsonTextEditor
{
    private const string NumberLiteral = @"-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?";

    /// <summary>
    /// Claves que este optimizador NUNCA puede escribir. Ninguna afecta a ventajas competitivas,
    /// y se bloquean explícitamente para que un cambio futuro del catálogo no las alcance.
    /// </summary>
    public static readonly HashSet<string> ProtectedKeys = new(StringComparer.Ordinal)
    {
        "characterAdditionalPhysics1", // física de personaje = ventaja competitiva
        "frameRateLimit",              // límite de FPS
        "reflexMode",                  // NVIDIA Reflex
        "antiLag2Enabled",             // AMD Anti-Lag
        "vSyncCount",                  // VSync
        "renderScale",                 // escala de renderizado (afecta puntería/visibilidad)
        "serverId",                    // identidad de servidor
        "login_md5"                    // sesión
    };

    public static void EnsureValidJson(string text, string path)
    {
        try
        {
            using var _ = JsonDocument.Parse(text);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"El archivo {path} no es JSON válido: {ex.Message}");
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
        if (!match.Success)
        {
            return null;
        }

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
            throw new InvalidDataException($"No se encontró una clave booleana '{key}'.");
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
            throw new InvalidDataException($"No se encontró la clave numérica '{key}'.");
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
            throw new InvalidOperationException($"La clave '{key}' está protegida y no puede ser modificada.");
        }
    }

    private static void RequireExactlyOne(string text, string key)
    {
        var count = CountKey(text, key);
        if (count == 0)
        {
            throw new InvalidDataException($"No se encontró la clave '{key}' en el archivo de configuración.");
        }

        if (count > 1)
        {
            throw new InvalidDataException($"La clave '{key}' aparece {count} veces; se requiere una única coincidencia.");
        }
    }
}
