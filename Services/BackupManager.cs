using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace NarakaOptimizer.Services;

/// <summary>
/// Copias de seguridad con rollback. Cada "Aplicar" genera una entrada con el contenido
/// original de todos los archivos que se van a modificar.
/// </summary>
internal sealed class BackupManager
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string HomeFolder { get; }
    public string BackupFolder { get; }
    private string IndexPath => Path.Combine(HomeFolder, "backups.json");

    public BackupManager()
    {
        HomeFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NarakaOptimizer");
        BackupFolder = Path.Combine(HomeFolder, "Backups");
        Directory.CreateDirectory(BackupFolder);
    }

    public BackupEntry CreateBackup(
        string description,
        IEnumerable<string> filePaths,
        IReadOnlyDictionary<string, string> originalValues)
    {
        var id = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        var directory = Path.Combine(BackupFolder, id);
        Directory.CreateDirectory(directory);

        var entry = new BackupEntry
        {
            Id = id,
            CreatedAt = DateTime.Now,
            Description = description,
            OriginalValues = new Dictionary<string, string>(originalValues)
        };

        var index = 0;
        foreach (var path in filePaths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path))
            {
                continue;
            }

            var safeName = Path.GetFileName(path);
            var backupPath = Path.Combine(directory, $"{++index:00}_{safeName}");
            File.Copy(path, backupPath, overwrite: true);
            entry.Files[path] = backupPath;
        }

        File.WriteAllText(Path.Combine(directory, "backup.json"),
            JsonSerializer.Serialize(entry, JsonOptions), new UTF8Encoding(false));

        var all = LoadIndex();
        all.Entries.Add(entry);
        SaveIndex(all);
        return entry;
    }

    public List<BackupEntry> GetBackups() =>
        LoadIndex().Entries.OrderByDescending(e => e.CreatedAt).ToList();

    public int Restore(BackupEntry entry)
    {
        var restored = 0;
        foreach (var (originalPath, backupPath) in entry.Files)
        {
            if (!File.Exists(backupPath))
            {
                throw new FileNotFoundException($"Falta la copia de seguridad de {originalPath}.", backupPath);
            }

            var parent = Path.GetDirectoryName(originalPath);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }

            File.Copy(backupPath, originalPath, overwrite: true);
            restored++;
        }

        return restored;
    }

    public void DeleteBackup(string id)
    {
        var directory = Path.Combine(BackupFolder, id);
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }

        var all = LoadIndex();
        all.Entries.RemoveAll(e => e.Id == id);
        SaveIndex(all);
    }

    private BackupIndex LoadIndex()
    {
        if (!File.Exists(IndexPath))
        {
            return new BackupIndex();
        }

        try
        {
            return JsonSerializer.Deserialize<BackupIndex>(File.ReadAllText(IndexPath)) ?? new BackupIndex();
        }
        catch (JsonException)
        {
            return new BackupIndex();
        }
    }

    private void SaveIndex(BackupIndex index)
    {
        File.WriteAllText(IndexPath, JsonSerializer.Serialize(index, JsonOptions), new UTF8Encoding(false));
    }
}
