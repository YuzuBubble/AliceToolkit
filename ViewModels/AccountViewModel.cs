using System.ComponentModel;
using System.IO;
using System.Security;
using System.Text.Json;
using AliceToolkit.Models;
using AliceToolkit.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AliceToolkit.ViewModels;

public sealed partial class AccountViewModel(
    IAccountProfileService profiles,
    IRegistryDiagnosticService diagnostics,
    IConfigService configs,
    ILauncherService launcher,
    IRuntimeLogService log) : ObservableObject
{
    private bool initialized;
    private int scanVersion;

    [ObservableProperty] private IReadOnlyList<LocalAccountProfile> items = [];
    [ObservableProperty] private LocalAccountProfile? selectedProfile;
    [ObservableProperty] private NoteRegion region;
    [ObservableProperty] private string remark = "";
    [ObservableProperty] private string uid = "";
    [ObservableProperty] private string activeProfileDisplay = "当前未选择本地档案";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string registryPath = "";
    [ObservableProperty] private string diagnosticStatus = "等待扫描。";
    [ObservableProperty] private IReadOnlyList<RegistryEntryName> registryEntries = [];

    public bool HasSelection => SelectedProfile is not null;

    public async Task InitializeAsync()
    {
        if (initialized)
        {
            return;
        }
        try
        {
            var saved = profiles.Load();
            LoadProfiles(saved, saved.SelectedId);
            initialized = true;
            await RefreshRegistryAsync();
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = error.Message;
            log.Write("读取本地账号档案失败", error);
        }
    }

    [RelayCommand]
    private void NewProfile()
    {
        SelectedProfile = null;
        Remark = "";
        Uid = "";
        Status = "填写备注、区服及可选 UID 后保存。";
    }

    [RelayCommand]
    private void SaveProfile()
    {
        try
        {
            var saved = profiles.Save(SelectedProfile?.Id, Region, Remark, Uid);
            LoadProfiles(profiles.Load(), saved.Id);
            Status = "已保存本地账号档案。";
            log.Write("保存本地账号档案");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = error.Message;
            log.Write("保存本地账号档案失败", error);
        }
    }

    [RelayCommand]
    private void UseProfile()
    {
        if (SelectedProfile is not { } profile)
        {
            return;
        }

        try
        {
            profiles.Select(profile.Id);
            SetActiveProfile(profiles.Load());
            Status = "已选择本地档案。请在对应区服的游戏登录页选择此账号。";
            log.Write("选择本地账号档案");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = error.Message;
            log.Write("选择本地账号档案失败", error);
        }
    }

    public void RemoveProfile(Guid id)
    {
        try
        {
            profiles.Remove(id);
            var saved = profiles.Load();
            LoadProfiles(saved, saved.SelectedId);
            Status = "已移除本地账号档案。";
            log.Write("移除本地账号档案");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = error.Message;
            log.Write("移除本地账号档案失败", error);
        }
    }

    [RelayCommand]
    private async Task OpenGameLoginAsync()
    {
        try
        {
            var processId = await Task.Run(() =>
            {
                if (launcher.IsGameRunning())
                {
                    return (int?)null;
                }

                var config = configs.Load() with { Launch = new LaunchSettings(), GameLaunchArguments = [] };
                using var process = launcher.Start(launcher.BuildCommand(config));
                return process.Id;
            });

            if (processId is null)
            {
                Status = "检测到游戏正在运行。请在游戏内退出当前账号，或先关闭游戏再重新打开。";
                log.Write("打开游戏登录入口时已有游戏进程");
                return;
            }

            Status = $"已打开游戏（PID {processId}）。请使用游戏的登录页选择账号。";
            log.Write("打开游戏登录入口");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = $"无法打开游戏。{error.Message}";
            log.Write("打开游戏登录入口失败", error);
        }
    }

    [RelayCommand]
    private async Task RefreshRegistryAsync()
    {
        var revision = ++scanVersion;
        var region = Region;
        RegistryPath = "";
        RegistryEntries = [];
        DiagnosticStatus = "正在扫描注册表名称…";
        try
        {
            var result = await Task.Run(() => diagnostics.Scan(region));
            if (revision != scanVersion)
            {
                return;
            }

            RegistryPath = result.Path;
            RegistryEntries = result.Entries;
            var summary = result.Exists ? $"找到 {result.Entries.Count} 个名称。" : "未发现该区服的注册表路径。";
            DiagnosticStatus = result.HasLegacyValueNames
                ? summary + "已发现传统 SDK 键值名，仅凭名称无法确认登录状态。"
                : summary + "当前游戏客户端 SDK 可能未写入传统注册表凭证或路径不匹配";
            log.Write("完成游戏注册表名称诊断");
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            if (revision == scanVersion)
            {
                DiagnosticStatus = $"注册表名称扫描失败。{error.Message}";
                log.Write("扫描游戏注册表名称失败", error);
            }
        }
    }

    partial void OnSelectedProfileChanged(LocalAccountProfile? value)
    {
        Remark = value?.Remark ?? "";
        Uid = value?.Uid ?? "";
        if (value is not null)
        {
            Region = value.Region;
        }
        OnPropertyChanged(nameof(HasSelection));
    }

    partial void OnRegionChanged(NoteRegion value)
    {
        if (initialized)
        {
            _ = RefreshRegistryAsync();
        }
    }

    private void LoadProfiles(AccountProfiles saved, Guid? desired)
    {
        Items = saved.Items;
        SelectedProfile = Items.FirstOrDefault(profile => profile.Id == desired) ?? Items.FirstOrDefault();
        SetActiveProfile(saved);
    }

    private void SetActiveProfile(AccountProfiles saved)
    {
        var active = saved.Items.FirstOrDefault(profile => profile.Id == saved.SelectedId);
        ActiveProfileDisplay = active is null ? "当前未选择本地档案" : $"当前档案 · {active.DisplayName}";
    }

    private static bool IsExpectedError(Exception error) => error is IOException or UnauthorizedAccessException
        or SecurityException or ArgumentException or InvalidOperationException or JsonException or Win32Exception;
}
