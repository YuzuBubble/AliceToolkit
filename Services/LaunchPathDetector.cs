using System.IO;
using System.Security;
using System.Text.Json;
using AliceToolkit.Models;
using Microsoft.Win32;

namespace AliceToolkit.Services;

internal static class LaunchPathDetector
{
    public static LaunchPaths Detect(LaunchPaths current)
    {
        var bundledRoot = Path.Combine(AppContext.BaseDirectory, "Tools", "XXMI");
        var bundledLauncher = Path.Combine(bundledRoot, "Resources", "Bin", LauncherService.XxmiExecutableName);
        var defaultXxmi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XXMI Launcher");
        var xxmi = FirstExecutable(LauncherService.XxmiExecutableName,
            current.XxmiExecutable,
            bundledLauncher,
            ReadAppPath(LauncherService.XxmiExecutableName),
            Path.Combine(defaultXxmi, "Resources", "Bin", LauncherService.XxmiExecutableName),
            Path.Combine(AppContext.BaseDirectory, "XXMI Launcher", "Resources", "Bin", LauncherService.XxmiExecutableName));

        var xxmiRoot = xxmi is null ? defaultXxmi : FindXxmiRoot(xxmi);
        var imported = ReadImporterPaths(xxmiRoot);
        var game = FirstExecutable(LauncherService.GameExecutableName,
            current.GameExecutable, ReadAppPath(LauncherService.GameExecutableName), imported.GameExecutable)
            ?? CommonGameExecutables().FirstOrDefault(File.Exists);

        var mods = string.Equals(xxmi, bundledLauncher, StringComparison.OrdinalIgnoreCase)
            ? FirstModsDirectory(imported.ModsDirectory) ?? Path.Combine(bundledRoot, "ZZMI", "Mods")
            : FirstModsDirectory(current.ModsDirectory, imported.ModsDirectory, Path.Combine(xxmiRoot, "ZZMI", "Mods"));
        return new LaunchPaths(game ?? current.GameExecutable, xxmi ?? current.XxmiExecutable, mods ?? current.ModsDirectory);
    }

    private static string? FirstExecutable(string expectedName, params string?[] candidates) =>
        candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path)
            && Path.GetFileName(path).Equals(expectedName, StringComparison.OrdinalIgnoreCase) && File.Exists(path));

    private static string? FirstModsDirectory(params string?[] candidates) =>
        candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path)
            && Path.GetFileName(Path.TrimEndingDirectorySeparator(path)).Equals("Mods", StringComparison.OrdinalIgnoreCase)
            && Directory.Exists(path));

    private static string? ReadAppPath(string fileName)
    {
        var key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + fileName;
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\" + key, null, null) as string
                ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\" + key, null, null) as string;
        }
        catch (Exception error) when (error is IOException or SecurityException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string FindXxmiRoot(string executable)
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(executable)!);
        var parent = directory.Parent;
        return directory.Name.Equals("Bin", StringComparison.OrdinalIgnoreCase)
            && parent?.Name.Equals("Resources", StringComparison.OrdinalIgnoreCase) == true
            && parent.Parent is not null
            ? parent.Parent.FullName
            : directory.FullName;
    }

    private static LaunchPaths ReadImporterPaths(string root)
    {
        try
        {
            using var file = File.OpenRead(Path.Combine(root, "XXMI Launcher Config.json"));
            using var json = JsonDocument.Parse(file);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("Importers", out var importers) &&
                importers.ValueKind == JsonValueKind.Object &&
                importers.TryGetProperty("ZZMI", out var zzmi) && zzmi.ValueKind == JsonValueKind.Object)
            {
                var gameFolder = ReadPath(zzmi, "game_folder", root);
                var importerFolder = ReadPath(zzmi, "importer_folder", root);
                return new LaunchPaths(
                    gameFolder is null ? "" : Path.Combine(gameFolder, LauncherService.GameExecutableName),
                    "", importerFolder is null ? "" : Path.Combine(importerFolder, "Mods"));
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            // XXMI 配置是一条只读的可选检测线索，仍可尝试约定目录。
        }

        return new LaunchPaths("", "", "");
    }

    private static string? ReadPath(JsonElement source, string key, string root)
    {
        if (!source.TryGetProperty(key, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
        {
            return null;
        }

        return Path.GetFullPath(value.GetString()!, root);
    }

    private static IEnumerable<string> CommonGameExecutables()
    {
        var gameName = LauncherService.GameExecutableName;
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var roots = new[] { programFiles, programFilesX86 }.Concat(DriveInfo.GetDrives()
            .Where(drive => drive.DriveType == DriveType.Fixed)
            .Select(drive => drive.RootDirectory.FullName));
        foreach (var root in roots.Where(path => path.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            yield return Path.Combine(root, "HoYoPlay", "games", "ZenlessZoneZero Game", gameName);
            yield return Path.Combine(root, "Steam", "steamapps", "common", "Zenless Zone Zero", "games", "ZenlessZoneZero Game", gameName);
            yield return Path.Combine(root, "ZenlessZoneZero Game", gameName);
        }
    }
}
