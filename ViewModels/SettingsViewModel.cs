using System.ComponentModel;
using System.IO;
using System.Security;
using System.Text.Json;
using AliceToolkit.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AliceToolkit.ViewModels;

public sealed partial class SettingsViewModel(
    LaunchViewModel launch,
    ILaunchSettingsService settings,
    IRuntimeLogService log) : ObservableObject
{
    [ObservableProperty] private string status = "";

    public LaunchViewModel Launch => launch;
    public string LogDirectory => log.DirectoryPath;

    [RelayCommand]
    private async Task DetectPathsAsync()
    {
        await launch.DetectPathsCommand.ExecuteAsync(null);
        Status = launch.LaunchStatus;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        if (launch.TrySaveSettings())
        {
            log.Write("保存启动设置");
        }
        Status = launch.LaunchStatus;
    }

    [RelayCommand]
    private void OpenLogs()
    {
        try
        {
            log.OpenDirectory();
            Status = "已打开本地运行日志目录。";
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = $"无法打开日志目录。{error.Message}";
            log.Write("打开运行日志目录失败", error);
        }
    }

    [RelayCommand]
    private async Task ExportSettingsAsync(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            await settings.ExportAsync(path);
            Status = "已导出保存的启动设置。";
            log.Write("导出启动设置");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = $"导出启动设置失败。{error.Message}";
            log.Write("导出启动设置失败", error);
        }
    }

    public void ResetSettings()
    {
        try
        {
            launch.ApplySavedSettings(settings.Reset());
            launch.LaunchStatus = "启动设置已恢复默认。";
            Status = launch.LaunchStatus;
            log.Write("重置启动设置");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = $"重置启动设置失败。{error.Message}";
            log.Write("重置启动设置失败", error);
        }
    }

    private static bool IsExpectedError(Exception error) => error is IOException or UnauthorizedAccessException
        or SecurityException or ArgumentException or InvalidOperationException or JsonException or Win32Exception;
}
