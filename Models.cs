using System;
using System.Collections.Generic;

namespace NarakaOptimizer;

internal enum GameLayout
{
    Unknown,
    Steam,
    Epic,
    XboxMsix,
    Custom
}

internal enum ConfigRole
{
    Graphics,
    Audio,
    BootConfig,
    LauncherSettings
}

internal enum ActionKind
{
    SetInteger,
    SetBoolean,
    ScaleNumbers
}

internal sealed record DiscoveredFile(
    ConfigRole Role,
    string Path,
    long Length,
    DateTime LastWriteTime);

internal sealed class ScanResult
{
    public bool IsNarakaInstall { get; set; }
    public GameLayout Layout { get; set; } = GameLayout.Unknown;
    public string Root { get; set; } = string.Empty;
    public string DataFolder { get; set; } = string.Empty;
    public string UserDataFolder { get; set; } = string.Empty;
    public List<DiscoveredFile> Files { get; } = new();
    public List<string> Warnings { get; } = new();

    public string? GetPath(ConfigRole role) =>
        Files.FirstOrDefault(f => f.Role == role && System.IO.File.Exists(f.Path))?.Path;
}

internal sealed record SettingAction
{
    public required string Key { get; init; }
    public required ActionKind Kind { get; init; }
    public required string Description { get; init; }

    // Used by SetInteger / SetBoolean / ScaleNumbers.
    public long IntegerValue { get; init; }
    public bool BooleanValue { get; init; }
    public double ScaleFactor { get; init; }

    public string TargetValueText => Kind switch
    {
        ActionKind.SetInteger => IntegerValue.ToString(),
        ActionKind.SetBoolean => BooleanValue ? "true" : "false",
        _ => $"x{ScaleFactor:0.##}"
    };
}

internal sealed class SettingDefinition
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Explanation { get; init; }
    public required ConfigRole Role { get; init; }
    public required List<SettingAction> Actions { get; init; }
    public bool IsOptionalValue { get; init; }
    public string[] ValueOptions { get; init; } = Array.Empty<string>();
    public int DefaultOptionIndex { get; init; }
}

internal sealed record PlannedChange(
    string SettingId,
    string FilePath,
    string Key,
    string OldValue,
    string NewValue);

internal sealed class BackupEntry
{
    public string Id { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Description { get; set; } = string.Empty;
    public Dictionary<string, string> Files { get; set; } = new(); // original path -> backup path
    public Dictionary<string, string> OriginalValues { get; set; } = new(); // "file|key" -> value
}

internal sealed class BackupIndex
{
    public List<BackupEntry> Entries { get; set; } = new();
}
