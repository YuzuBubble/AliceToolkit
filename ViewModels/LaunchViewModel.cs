using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Security;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AliceToolkit.Models;
using AliceToolkit.Services;

namespace AliceToolkit.ViewModels;

public sealed partial class LaunchViewModel : ObservableObject
{
    private readonly IConfigService configs;
    private readonly ILauncherService launcher;
    private readonly IGameChannelService channels;
    private readonly IModService modService;
    private string[] gameArguments = [];
    private string[] xxmiArguments = [];
    private IReadOnlyList<ModIni> mods = [];
    private string? scannedDirectory;
    private bool initialized;
    private int settingsRevision;

    [ObservableProperty] private string gameExecutablePath = "";
    [ObservableProperty] private string xxmiLauncherPath = "";
    [ObservableProperty] private string modsDirectory = "";
    [ObservableProperty] private GameLaunchMode mode;
    [ObservableProperty] private string alternateGamePath = "";
    [ObservableProperty] private GameChannel targetChannel;
    [ObservableProperty] private GameChannelStatus channelStatus = new(null, null, false, "");
    [ObservableProperty] private string channelOperation = "";
    [ObservableProperty] private bool workingWithChannel;
    [ObservableProperty] private bool popupWindow;
    [ObservableProperty] private bool useCustomResolution;
    [ObservableProperty] private string screenWidth = "1920";
    [ObservableProperty] private string screenHeight = "1080";
    [ObservableProperty] private string extraArguments = "";
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private bool taggedOnly;
    [ObservableProperty] private string launchStatus = "";
    [ObservableProperty] private string modsStatus = "";
    [ObservableProperty] private bool workingWithMods;

    public LaunchViewModel(IConfigService configs, ILauncherService launcher, IGameChannelService channels, IModService modService)
    {
        this.configs = configs;
        this.launcher = launcher;
        this.channels = channels;
        this.modService = modService;
        ApplySavedSettings(configs.Load());
    }

    internal void ApplySavedSettings(AppConfig config)
    {
        settingsRevision++;
        gameArguments = config.GameLaunchArguments ?? [];
        xxmiArguments = config.XxmiLaunchArguments ?? [];
        var settings = config.Launch ?? new LaunchSettings();

        AlternateGamePath = config.AlternateGamePath ?? "";
        GameExecutablePath = config.GameExecutablePath ?? "";
        XxmiLauncherPath = config.XxmiLauncherPath ?? "";
        ModsDirectory = settings.ModsDirectory ?? "";
        Mode = settings.Mode;
        TargetChannel = settings.TargetChannel;
        PopupWindow = settings.PopupWindow;
        UseCustomResolution = settings.UseCustomResolution;
        ScreenWidth = settings.ScreenWidth ?? "1920";
        ScreenHeight = settings.ScreenHeight ?? "1080";
        ExtraArguments = settings.ExtraArguments ?? "";
        RefreshPreview();
        RefreshChannel();
    }

    public string CommandPreview
    {
        get
        {
            try
            {
                return launcher.FormatCommand(launcher.BuildCommand(Snapshot()));
            }
            catch (Exception error) when (error is ArgumentException or Win32Exception)
            {
                return DescribeError(error);
            }
        }
    }

    public bool CanModifyMods => !WorkingWithMods;
    public bool CanEditChannel => !WorkingWithChannel;
    public bool UseVisualPatches
    {
        get => Mode == GameLaunchMode.Xxmi;
        set => Mode = value ? GameLaunchMode.Xxmi : GameLaunchMode.Official;
    }
    public string VisualPatchStatus => File.Exists(XxmiLauncherPath) ? "补丁组件已就绪" : "尚未找到补丁组件";

    public IEnumerable<ModIni> VisibleMods
    {
        get
        {
            var terms = SearchText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return mods.Where(mod => (!TaggedOnly || mod.Tags.Length > 0) &&
                terms.All(term => mod.RelativePath.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    mod.Tags.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public async Task InitializeAsync()
    {
        if (!initialized)
        {
            initialized = true;
            await DetectPathsAsync();
        }
        RefreshChannel();
    }

    public async Task SetModEnabledAsync(ModIni mod, bool enabled)
    {
        if (WorkingWithMods || scannedDirectory is null || !mods.Contains(mod))
        {
            return;
        }

        var directory = scannedDirectory;
        WorkingWithMods = true;
        try
        {
            var updated = await Task.Run(() => modService.SetEnabled(directory, mod, enabled));
            if (scannedDirectory != directory)
            {
                return;
            }

            mods = mods.Select(item => item == mod ? updated : item)
                .OrderBy(item => item.RelativePath, StringComparer.OrdinalIgnoreCase).ToArray();
            OnPropertyChanged(nameof(VisibleMods));
            ModsStatus = enabled ? $"已启用 {updated.RelativePath}" : $"已禁用 {updated.RelativePath}";
            try
            {
                if (await Task.Run(launcher.IsGameRunning) && scannedDirectory == directory)
                {
                    ModsStatus += "。游戏正在运行，若使用了 ZZMI，请回到游戏按 F10 重载。";
                }
            }
            catch (Exception error) when (error is Win32Exception or InvalidOperationException)
            {
                if (scannedDirectory == directory)
                {
                    ModsStatus += "。若游戏已通过 ZZMI 运行，请在游戏内按 F10。";
                }
            }
        }
        catch (Exception error) when (IsOperationError(error))
        {
            if (scannedDirectory == directory)
            {
                ModsStatus = DescribeError(error);
            }
        }
        finally
        {
            WorkingWithMods = false;
        }
    }

    [RelayCommand]
    private async Task DetectPathsAsync()
    {
        var revision = settingsRevision;
        var current = new LaunchPaths(GameExecutablePath, XxmiLauncherPath, ModsDirectory);
        try
        {
            var detected = await Task.Run(() => launcher.DetectPaths(current));
            if (revision != settingsRevision)
            {
                return;
            }
            if (GameExecutablePath == current.GameExecutable)
            {
                GameExecutablePath = detected.GameExecutable;
            }
            if (XxmiLauncherPath == current.XxmiExecutable)
            {
                XxmiLauncherPath = detected.XxmiExecutable;
            }
            if (ModsDirectory == current.ModsDirectory)
            {
                ModsDirectory = detected.ModsDirectory;
            }

            LaunchStatus = File.Exists(GameExecutablePath) ? "已找到游戏。" : "请在「设置」中选择游戏主程序。";
            if (!string.IsNullOrWhiteSpace(ModsDirectory))
            {
                await ReloadModsAsync();
            }
        }
        catch (Exception error) when (IsOperationError(error))
        {
            if (revision == settingsRevision)
            {
                LaunchStatus = DescribeError(error);
            }
        }
    }

    [RelayCommand]
    private void SaveSettings() => TrySaveSettings();

    internal bool TrySaveSettings()
    {
        try
        {
            var snapshot = Snapshot();
            launcher.BuildCommand(snapshot);
            Persist(snapshot);
            LaunchStatus = "已保存启动设置。";
            return true;
        }
        catch (Exception error) when (IsOperationError(error))
        {
            LaunchStatus = DescribeError(error);
            return false;
        }
    }

    private async Task<AppConfig> PrepareServerAsync(AppConfig snapshot)
    {
        var target = snapshot.Launch.TargetChannel;
        var active = channels.Inspect(snapshot.GameExecutablePath);
        if (active.NeedsRecovery)
            throw new InvalidOperationException("请先恢复中断的切换。");
        if (target == GameChannel.Current) return snapshot;
        if (active.Channel is null) throw new InvalidOperationException(active.Detail);
        if (active.Channel == target) return snapshot;
        if (launcher.IsGameRunning()) throw new InvalidOperationException("请先退出游戏。");

        var overseas = target == GameChannel.International;
        if (overseas != (active.Channel == GameChannel.International))
        {
            var other = channels.Inspect(snapshot.AlternateGamePath);
            if (other.NeedsRecovery) throw new InvalidOperationException("另一套客户端存在未完成的切换，请先恢复。");
            if (other.Channel is null || (other.Channel == GameChannel.International) != overseas)
                throw new InvalidOperationException("请展开「客户端管理」后选择另一套已安装的" + (overseas ? "国际服" : "国服") + "客户端。");
            snapshot = snapshot with
            {
                GameExecutablePath = snapshot.AlternateGamePath,
                AlternateGamePath = snapshot.GameExecutablePath,
                Launch = snapshot.Launch with { Mode = GameLaunchMode.Official }
            };
            active = other;
        }

        if (!overseas && active.Channel != target)
            await SwitchForLaunchAsync(snapshot.GameExecutablePath, target);
        return snapshot;
    }

    private bool CanStartGame() => !WorkingWithChannel;

    [RelayCommand(CanExecute = nameof(CanStartGame))]
    private async Task StartGameAsync()
    {
        var snapshot = Snapshot();
        try
        {
            var target = snapshot.Launch.TargetChannel;
            if (snapshot.Launch.Mode == GameLaunchMode.Xxmi &&
                (target != GameChannel.Current || channels.Inspect(snapshot.GameExecutablePath).Channel == GameChannel.International))
                throw new InvalidOperationException("请先关闭视觉补丁再切换服务器。补丁模式仅支持国服当前渠道。");
            var command = launcher.BuildCommand(snapshot);
            var prepared = await PrepareServerAsync(snapshot);
            if (prepared != snapshot) command = launcher.BuildCommand(prepared);
            Persist(prepared);
            if (prepared != snapshot) ApplySavedSettings(prepared);
            using var process = launcher.Start(command);
            LaunchStatus = $"已启动进程，PID {process.Id}。";
            if (snapshot.Launch.Mode == GameLaunchMode.Xxmi)
            {
                await process.WaitForExitAsync();
                LaunchStatus = $"XXMI 启动器已退出，退出码 {process.ExitCode}。";
            }
        }
        catch (Exception error) when (IsOperationError(error))
        {
            LaunchStatus = DescribeError(error);
        }
    }

    private bool CanSwitchChannel() => !WorkingWithChannel && !ChannelStatus.NeedsRecovery &&
        ChannelStatus.Channel is { } current && TargetChannel != GameChannel.Current && current != TargetChannel;

    [RelayCommand(CanExecute = nameof(CanSwitchChannel))]
    private async Task SwitchChannelAsync()
    {
        try
        {
            var snapshot = Snapshot();
            launcher.BuildCommand(snapshot);
            var prepared = await PrepareServerAsync(snapshot);
            var switched = prepared with { Launch = prepared.Launch with { TargetChannel = GameChannel.Current } };
            Persist(switched);
            ApplySavedSettings(switched);
            ChannelOperation = $"已切换至{GameChannelStatus.DisplayName(snapshot.Launch.TargetChannel)}。";
            LaunchStatus = "";
        }
        catch (Exception error) when (IsOperationError(error))
        {
            ChannelOperation = DescribeError(error);
        }
    }

    private async Task SwitchForLaunchAsync(string executable, GameChannel target)
    {
        WorkingWithChannel = true;
        try
        {
            var progress = new Progress<string>(message => ChannelOperation = message);
            var status = await channels.SwitchAsync(executable, target, progress);
            ChannelOperation = $"已确认客户端为{GameChannelStatus.DisplayName(target)} · {status.Version}。";
        }
        catch (Exception error) when (IsOperationError(error))
        {
            ChannelOperation = DescribeError(error);
            throw;
        }
        finally
        {
            RefreshChannel();
            WorkingWithChannel = false;
        }
    }

    private bool CanRecoverChannel() => !WorkingWithChannel && ChannelStatus.NeedsRecovery;

    [RelayCommand(CanExecute = nameof(CanRecoverChannel))]
    private async Task RecoverChannelAsync()
    {
        WorkingWithChannel = true;
        ChannelOperation = "正在恢复上次切换前的渠道文件…";
        try
        {
            await channels.RecoverAsync(GameExecutablePath.Trim());
            ChannelOperation = "已恢复上次切换前的渠道。";
        }
        catch (Exception error) when (IsOperationError(error))
        {
            ChannelOperation = DescribeError(error);
        }
        finally
        {
            RefreshChannel();
            WorkingWithChannel = false;
        }
    }

    [RelayCommand]
    private void RefreshChannel() => ChannelStatus = channels.Inspect(GameExecutablePath.Trim());

    [RelayCommand]
    private async Task ReloadModsAsync()
    {
        if (WorkingWithMods)
        {
            return;
        }

        var directory = ModsDirectory;
        WorkingWithMods = true;
        ModsStatus = "正在扫描 INI 文件…";
        try
        {
            var results = await Task.Run(() => modService.Scan(directory));
            if (directory == ModsDirectory)
            {
                mods = results;
                scannedDirectory = directory;
                OnPropertyChanged(nameof(VisibleMods));
                ModsStatus = $"找到 {mods.Count} 个 INI 文件。";
            }
        }
        catch (Exception error) when (IsOperationError(error))
        {
            if (directory == ModsDirectory)
            {
                ClearMods();
                ModsStatus = DescribeError(error);
            }
        }
        finally
        {
            WorkingWithMods = false;
        }
    }

    partial void OnGameExecutablePathChanged(string value)
    {
        RefreshPreview();
        ChannelOperation = "";
        RefreshChannel();
    }
    partial void OnTargetChannelChanged(GameChannel value) => SwitchChannelCommand.NotifyCanExecuteChanged();
    partial void OnChannelStatusChanged(GameChannelStatus value) => NotifyChannelCommands();
    partial void OnWorkingWithChannelChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEditChannel));
        StartGameCommand.NotifyCanExecuteChanged();
        NotifyChannelCommands();
    }
    partial void OnXxmiLauncherPathChanged(string value)
    {
        RefreshPreview();
        OnPropertyChanged(nameof(VisualPatchStatus));
    }
    partial void OnModeChanged(GameLaunchMode value)
    {
        RefreshPreview();
        OnPropertyChanged(nameof(UseVisualPatches));
    }
    partial void OnPopupWindowChanged(bool value) => RefreshPreview();
    partial void OnUseCustomResolutionChanged(bool value) => RefreshPreview();
    partial void OnScreenWidthChanged(string value) => RefreshPreview();
    partial void OnScreenHeightChanged(string value) => RefreshPreview();
    partial void OnExtraArgumentsChanged(string value) => RefreshPreview();
    partial void OnSearchTextChanged(string value) => OnPropertyChanged(nameof(VisibleMods));
    partial void OnTaggedOnlyChanged(bool value) => OnPropertyChanged(nameof(VisibleMods));
    partial void OnWorkingWithModsChanged(bool value) => OnPropertyChanged(nameof(CanModifyMods));

    partial void OnModsDirectoryChanged(string value)
    {
        ClearMods();
        ModsStatus = "选择路径后可扫描 Mods。";
    }

    private void ClearMods()
    {
        scannedDirectory = null;
        mods = [];
        OnPropertyChanged(nameof(VisibleMods));
    }

    private void RefreshPreview() => OnPropertyChanged(nameof(CommandPreview));

    private void NotifyChannelCommands()
    {
        SwitchChannelCommand.NotifyCanExecuteChanged();
        RecoverChannelCommand.NotifyCanExecuteChanged();
    }

    private AppConfig Snapshot() => new()
    {
        AlternateGamePath = AlternateGamePath.Trim(),
        GameExecutablePath = GameExecutablePath.Trim(),
        XxmiLauncherPath = XxmiLauncherPath.Trim(),
        GameLaunchArguments = gameArguments,
        XxmiLaunchArguments = xxmiArguments,
        Launch = new LaunchSettings
        {
            Mode = Mode,
            TargetChannel = TargetChannel,
            ModsDirectory = ModsDirectory.Trim(),
            PopupWindow = PopupWindow,
            UseCustomResolution = UseCustomResolution,
            ScreenWidth = ScreenWidth,
            ScreenHeight = ScreenHeight,
            ExtraArguments = ExtraArguments
        }
    };

    private void Persist(AppConfig snapshot)
    {
        configs.Save(configs.Load() with
        {
            AlternateGamePath = snapshot.AlternateGamePath,
            GameExecutablePath = snapshot.GameExecutablePath,
            XxmiLauncherPath = snapshot.XxmiLauncherPath,
            Launch = snapshot.Launch
        });
    }

    private static bool IsOperationError(Exception error) => error is
        IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException
        or Win32Exception or JsonException or HttpRequestException or SecurityException or OperationCanceledException;

    private static string DescribeError(Exception error) => error switch
    {
        Win32Exception native => $"{native.Message}（Windows 错误码 {native.NativeErrorCode}）",
        OperationCanceledException => "渠道操作已取消或超时，请重试。",
        _ => error.Message
    };
}
