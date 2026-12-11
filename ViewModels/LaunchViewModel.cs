using System.ComponentModel;
using System.IO;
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

    public LaunchViewModel(IConfigService configs, ILauncherService launcher, IModService modService)
    {
        this.configs = configs;
        this.launcher = launcher;
        this.modService = modService;
        ApplySavedSettings(configs.Load());
    }

    internal void ApplySavedSettings(AppConfig config)
    {
        settingsRevision++;
        gameArguments = config.GameLaunchArguments ?? [];
        xxmiArguments = config.XxmiLaunchArguments ?? [];
        var settings = config.Launch ?? new LaunchSettings();

        GameExecutablePath = config.GameExecutablePath ?? "";
        XxmiLauncherPath = config.XxmiLauncherPath ?? "";
        ModsDirectory = settings.ModsDirectory ?? "";
        Mode = settings.Mode;
        PopupWindow = settings.PopupWindow;
        UseCustomResolution = settings.UseCustomResolution;
        ScreenWidth = settings.ScreenWidth ?? "1920";
        ScreenHeight = settings.ScreenHeight ?? "1080";
        ExtraArguments = settings.ExtraArguments ?? "";
        RefreshPreview();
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

            var missing = new List<string>();
            if (!File.Exists(GameExecutablePath)) missing.Add("游戏");
            if (!File.Exists(XxmiLauncherPath)) missing.Add("XXMI");
            if (!Directory.Exists(ModsDirectory)) missing.Add("Mods");
            LaunchStatus = missing.Count == 0 ? "已找到三项路径。" : $"请手动选择：{string.Join("、", missing)}。";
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

    [RelayCommand]
    private async Task StartGameAsync()
    {
        var snapshot = Snapshot();
        try
        {
            var command = launcher.BuildCommand(snapshot);
            Persist(snapshot);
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

    partial void OnGameExecutablePathChanged(string value) => RefreshPreview();
    partial void OnXxmiLauncherPathChanged(string value) => RefreshPreview();
    partial void OnModeChanged(GameLaunchMode value) => RefreshPreview();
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

    private AppConfig Snapshot() => new()
    {
        GameExecutablePath = GameExecutablePath.Trim(),
        XxmiLauncherPath = XxmiLauncherPath.Trim(),
        GameLaunchArguments = gameArguments,
        XxmiLaunchArguments = xxmiArguments,
        Launch = new LaunchSettings
        {
            Mode = Mode,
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
            GameExecutablePath = snapshot.GameExecutablePath,
            XxmiLauncherPath = snapshot.XxmiLauncherPath,
            Launch = snapshot.Launch
        });
    }

    private static bool IsOperationError(Exception error) => error is
        IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException
        or Win32Exception or JsonException or SecurityException;

    private static string DescribeError(Exception error) => error is Win32Exception native
        ? $"{native.Message}（Windows 错误码 {native.NativeErrorCode}）"
        : error.Message;
}
