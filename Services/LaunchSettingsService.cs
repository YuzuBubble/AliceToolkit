using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

public sealed class LaunchSettingsService(IConfigService configs) : ILaunchSettingsService
{
    private static readonly JsonSerializerOptions ExportOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter<GameLaunchMode>(JsonNamingPolicy.CamelCase, false),
            new JsonStringEnumConverter<GameChannel>(JsonNamingPolicy.CamelCase, false)
        }
    };

    public Task ExportAsync(string path, CancellationToken cancellationToken = default)
    {
        if (string.Equals(Path.GetFullPath(path), ToolkitDataPaths.ConfigPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("请选择其他文件名或目录，保留工具箱正在使用的配置文件。");
        }

        var config = configs.Load();
        var launch = config.Launch ?? new LaunchSettings();
        return AtomicJsonFile.WriteAsync(path, new
        {
            format = "AliceToolkit.LaunchSettings",
            version = 2,
            alternateGamePath = config.AlternateGamePath,
            gameExecutablePath = config.GameExecutablePath ?? "",
            xxmiLauncherPath = config.XxmiLauncherPath ?? "",
            modsDirectory = launch.ModsDirectory ?? "",
            defaultMode = launch.Mode,
            targetChannel = launch.TargetChannel,
            popupWindow = launch.PopupWindow,
            useCustomResolution = launch.UseCustomResolution,
            screenWidth = launch.ScreenWidth,
            screenHeight = launch.ScreenHeight
        }, ExportOptions, cancellationToken);
    }

    public AppConfig Reset()
    {
        var defaults = new AppConfig();
        var current = configs.Load() with
        {
            AlternateGamePath = "",
            GameExecutablePath = defaults.GameExecutablePath,
            XxmiLauncherPath = defaults.XxmiLauncherPath,
            GameLaunchArguments = defaults.GameLaunchArguments,
            XxmiLaunchArguments = defaults.XxmiLaunchArguments,
            Launch = defaults.Launch
        };
        configs.Save(current);
        return current;
    }
}
