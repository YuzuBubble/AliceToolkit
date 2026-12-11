using System.IO;

namespace AliceToolkit.Helpers;

internal static class ToolkitDataPaths
{
    public static string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZZZToolkit");

    public static string ConfigPath => Path.Combine(DirectoryPath, "config.json");
    public static string LogsPath => Path.Combine(DirectoryPath, "Logs");
}
