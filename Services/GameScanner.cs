using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NarakaOptimizer.Services;

/// <summary>
/// Descubre la estructura de la instalación en lugar de asumir una única ruta.
/// Soporta las variantes detectadas de NARAKA: BLADEPOINT (Steam/Epic, Xbox/MSIX y carpetas personalizadas).
/// </summary>
internal static class GameScanner
{
    private const int MaxDepth = 4;
    private const int MaxDirectoriesVisited = 4000;

    private static readonly string[] InstallFolderNames =
    {
        "NARAKA- BLADEPOINT", "Naraka Bladepoint", "NarakaBladepoint"
    };

    /// <summary>
    /// Sugiere la carpeta raíz del juego buscando en las ubicaciones habituales de Xbox, Steam y Epic.
    /// Devuelve cadena vacía si no encuentra ninguna; es solo el valor inicial del campo de ruta.
    /// </summary>
    public static string SuggestInstallPath()
    {
        var roots = new List<string>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady || drive.DriveType != DriveType.Fixed)
            {
                continue;
            }

            var p = drive.RootDirectory.FullName;
            roots.Add(Path.Combine(p, "XboxGames"));
            roots.Add(Path.Combine(p, "SteamLibrary", "steamapps", "common"));
            roots.Add(Path.Combine(p, "Program Files", "Steam", "steamapps", "common"));
            roots.Add(Path.Combine(p, "Program Files (x86)", "Steam", "steamapps", "common"));
            roots.Add(Path.Combine(p, "Program Files", "Epic Games"));
        }

        foreach (var root in roots)
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            foreach (var name in InstallFolderNames)
            {
                var candidate = Path.Combine(root, name);
                if (!Directory.Exists(candidate))
                {
                    continue;
                }

                if (File.Exists(Path.Combine(candidate, "NarakaBladepoint.exe")) ||
                    Directory.Exists(Path.Combine(candidate, "NarakaBladepoint_Data")) ||
                    File.Exists(Path.Combine(candidate, "Content", "MicrosoftGame.Config")))
                {
                    return candidate;
                }
            }
        }

        return string.Empty;
    }

    private static readonly string[] ForbiddenSegments =
    {
        "logs", "log", "downloadcache", "prepatch", "ccrecord", "streamingassets"
    };

    public static ScanResult Scan(string? root)
    {
        var result = new ScanResult();

        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            result.Warnings.Add("La ruta no existe o está vacía.");
            return result;
        }

        result.Root = Path.GetFullPath(root.Trim().Trim('"'));
        result.Layout = DetectLayout(result.Root);

        var found = FindFilesByNames(result.Root, new[]
        {
            "NarakaBladepoint.exe", "NarakaBladepoint_Data", "QualitySettingsData.txt",
            "QualitySettingsData.json", "AudioPreference.json", "setting.json", "MicrosoftGame.Config",
            "boot.config"
        });

        string? Exe(string name) => found.FirstOrDefault(p =>
            string.Equals(Path.GetFileName(p), name, StringComparison.OrdinalIgnoreCase));

        string? DataDir() => found
            .Where(p => Directory.Exists(p) &&
                        string.Equals(Path.GetFileName(p), "NarakaBladepoint_Data", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Count(c => c == Path.DirectorySeparatorChar))
            .FirstOrDefault();

        var exe = Exe("NarakaBladepoint.exe") ?? Exe("StartGame.exe");
        var data = DataDir();
        result.IsNarakaInstall = exe is not null || data is not null;
        result.DataFolder = data ?? string.Empty;

        if (!result.IsNarakaInstall)
        {
            result.Warnings.Add("No se encontró NarakaBladepoint.exe ni la carpeta NarakaBladepoint_Data. " +
                                "Comprueba que la ruta sea la carpeta raíz del juego.");
            return result;
        }

        // Gráficos: QualitySettingsData.txt (o .json en algunas versiones).
        var graphics = found.FirstOrDefault(p =>
            Path.GetFileName(p).StartsWith("QualitySettingsData", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(p) &&
            (string.IsNullOrEmpty(data) || p.StartsWith(data, StringComparison.OrdinalIgnoreCase)));

        if (graphics is not null)
        {
            AddFile(result, ConfigRole.Graphics, graphics);
        }
        else
        {
            result.Warnings.Add("No se encontró QualitySettingsData.txt dentro de NarakaBladepoint_Data.");
        }

        // Audio: el juego guarda AudioPreference.json en LocalLow, no en la carpeta de instalación.
        var localLow = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "AppData", "LocalLow", "24Entertainment", "Naraka");
        if (Directory.Exists(localLow))
        {
            result.UserDataFolder = localLow;
        }

        var audio = found.FirstOrDefault(p =>
            string.Equals(Path.GetFileName(p), "AudioPreference.json", StringComparison.OrdinalIgnoreCase) && File.Exists(p));

        if (audio is null && Directory.Exists(localLow))
        {
            var candidate = Path.Combine(localLow, "AudioPreference.json");
            if (File.Exists(candidate))
            {
                audio = candidate;
            }
        }

        if (audio is not null)
        {
            AddFile(result, ConfigRole.Audio, audio);
        }
        else
        {
            result.Warnings.Add("No se encontró AudioPreference.json (audio). " +
                                "Inicia el juego una vez para que lo genere.");
        }

        // Motor de Unity: boot.config es texto clave=valor, no JSON.
        var boot = found.FirstOrDefault(p =>
            string.Equals(Path.GetFileName(p), "boot.config", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(p) &&
            (string.IsNullOrEmpty(data) || p.StartsWith(data, StringComparison.OrdinalIgnoreCase)));
        if (boot is not null)
        {
            AddFile(result, ConfigRole.BootConfig, boot);
        }
        else
        {
            result.Warnings.Add("No se encontró boot.config dentro de NarakaBladepoint_Data.");
        }

        // Ajustes del launcher (solo informativo; este optimizador no lo modifica).
        var launcher = found.FirstOrDefault(p =>
            string.Equals(Path.GetFileName(p), "setting.json", StringComparison.OrdinalIgnoreCase) && File.Exists(p));
        if (launcher is not null)
        {
            AddFile(result, ConfigRole.LauncherSettings, launcher);
        }

        return result;
    }

    private static void AddFile(ScanResult result, ConfigRole role, string path)
    {
        var info = new FileInfo(path);
        result.Files.Add(new DiscoveredFile(role, path, info.Length, info.LastWriteTime));
    }

    private static GameLayout DetectLayout(string root)
    {
        var normalized = root.ToLowerInvariant();
        if (normalized.Contains("xboxgames") ||
            File.Exists(Path.Combine(root, "Content", "MicrosoftGame.Config")) ||
            File.Exists(Path.Combine(root, "MicrosoftGame.Config")))
        {
            return GameLayout.XboxMsix;
        }

        if (normalized.Contains("steamapps"))
        {
            return GameLayout.Steam;
        }

        if (normalized.Contains("epic games"))
        {
            return GameLayout.Epic;
        }

        return GameLayout.Custom;
    }

    /// <summary>
    /// Recorrido acotado: evita colgarse con instalaciones grandes y no entra en carpetas de logs/caché.
    /// </summary>
    private static List<string> FindFilesByNames(string root, IReadOnlyCollection<string> names)
    {
        var matches = new List<string>();
        var queue = new Queue<(string Path, int Depth)>();
        queue.Enqueue((root, 0));
        var visited = 0;

        while (queue.Count > 0 && visited < MaxDirectoriesVisited)
        {
            var (dir, depth) = queue.Dequeue();
            visited++;

            string[] files;
            try
            {
                files = Directory.GetFiles(dir);
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                if (names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
                {
                    matches.Add(file);
                }
            }

            if (depth >= MaxDepth)
            {
                continue;
            }

            string[] dirs;
            try
            {
                dirs = Directory.GetDirectories(dir);
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var child in dirs)
            {
                var segment = Path.GetFileName(child);
                if (ForbiddenSegments.Any(s => string.Equals(s, segment, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var attributes = File.GetAttributes(child);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }

                queue.Enqueue((child, depth + 1));
            }
        }

        return matches;
    }
}
