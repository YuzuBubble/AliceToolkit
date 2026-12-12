using System.Diagnostics;
using System.Globalization;
using System.IO;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services.Channels;

namespace AliceToolkit.Services;

public sealed class LauncherService : ILauncherService
{
    public const string GameExecutableName = "ZenlessZoneZero.exe";
    public const string XxmiExecutableName = "XXMI Launcher.exe";

    public LaunchPaths DetectPaths(LaunchPaths current) => LaunchPathDetector.Detect(current);

    public LaunchCommand BuildCommand(AppConfig config)
    {
        var settings = config.Launch ?? new LaunchSettings();
        var useXxmi = settings.Mode == GameLaunchMode.Xxmi;
        var executable = useXxmi ? config.XxmiLauncherPath : config.GameExecutablePath;
        var expectedName = useXxmi ? XxmiExecutableName : GameExecutableName;
        if (!string.IsNullOrWhiteSpace(executable) &&
            !string.Equals(Path.GetFileName(executable.Trim()), expectedName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"请选择 {expectedName}。");
        }
        var arguments = new List<string>();
        if (useXxmi)
        {
            arguments.AddRange(["--nogui", "--xxmi", "ZZMI"]);
            arguments.AddRange(config.XxmiLaunchArguments ?? []);
        }

        arguments.AddRange(config.GameLaunchArguments ?? []);
        if (settings.PopupWindow)
        {
            arguments.Add("-popupwindow");
        }

        if (settings.UseCustomResolution)
        {
            arguments.AddRange([
                "-screen-width", ParseDimension(settings.ScreenWidth, "宽度"),
                "-screen-height", ParseDimension(settings.ScreenHeight, "高度")
            ]);
        }

        arguments.AddRange(WindowsArguments.Parse(settings.ExtraArguments));
        if (useXxmi && arguments.Skip(3).Any(IsImporterOption))
        {
            throw new ArgumentException("XXMI 模式固定使用 ZZMI，请从额外参数中移除 --xxmi 选项。");
        }

        if (arguments.Any(argument => argument is null || argument.Contains('\0')))
        {
            throw new ArgumentException("启动参数不能包含空字符。");
        }
        return new LaunchCommand(string.IsNullOrWhiteSpace(executable) ? expectedName : executable.Trim(), arguments)
        {
            ExpectedChannel = useXxmi ? GameChannel.Current : settings.TargetChannel
        };
    }

    public string FormatCommand(LaunchCommand command) => string.Join(' ',
        new[] { WindowsArguments.Quote(command.Executable, always: true) }
            .Concat(command.Arguments.Select(argument => WindowsArguments.Quote(argument))));

    public Process Start(LaunchCommand command)
    {
        if (!Path.IsPathFullyQualified(command.Executable))
        {
            throw new ArgumentException("请选择启动程序的完整路径。");
        }

        var executable = Path.GetFullPath(command.Executable);
        if (!File.Exists(executable))
        {
            throw new FileNotFoundException("找不到启动程序。", executable);
        }

        var workspace = Path.GetFileName(executable).Equals(GameExecutableName, StringComparison.OrdinalIgnoreCase)
            ? new GameChannelWorkspace(executable)
            : null;
        using var lease = workspace?.Hold();
        workspace?.EnsureReadyToLaunch(command.ExpectedChannel);
        if (workspace is not null && command.ExpectedChannel != GameChannel.Current && IsNativeGameRunning())
        {
            throw new InvalidOperationException("《绝区零》已在运行，请先退出游戏。");
        }

        var info = new ProcessStartInfo(executable)
        {
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            UseShellExecute = true
        };
        foreach (var argument in command.Arguments)
        {
            info.ArgumentList.Add(argument);
        }
        return Process.Start(info) ?? throw new InvalidOperationException("Windows 未返回启动进程。");
    }

    public bool IsGameRunning() => IsNativeGameRunning();

    internal static bool IsNativeGameRunning()
    {
        var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameExecutableName));
        try
        {
            return processes.Any(process => !process.HasExited);
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    private static string ParseDimension(string value, string label)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var size) || size <= 0)
        {
            throw new ArgumentException($"自定义分辨率的{label}必须为正整数。");
        }
        return size.ToString(CultureInfo.InvariantCulture);
    }

    private static bool IsImporterOption(string argument)
    {
        if (argument is null)
        {
            return false;
        }
        var option = argument.Split('=', 2)[0];
        return option.Length > 2 && option.StartsWith("--", StringComparison.Ordinal)
            && "--xxmi".StartsWith(option, StringComparison.Ordinal);
    }
}
