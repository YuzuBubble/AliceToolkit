using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AliceToolkit.Models;
using AliceToolkit.Services.Notes;

namespace AliceToolkit.ViewModels;

public sealed partial class NoteViewModel : ObservableObject, IDisposable
{
    private readonly INoteSettingsService settings;
    private readonly INoteApiClient api;
    private readonly INoteNotifier notifier;
    private readonly TimeProvider clock;
    private readonly DispatcherTimer timer;
    private NoteSnapshot? snapshot;
    private NoteReminderSettings appliedReminder = new();
    private Guid? configuredAccountId;
    private bool initialized;
    private bool reminderShown;

    [ObservableProperty] private IReadOnlyList<NoteAccount> accounts = [];
    [ObservableProperty] private NoteAccount? selectedAccount;

    [ObservableProperty] private NoteRegion parameterRegion;
    [ObservableProperty] private string appVersion = "";
    [ObservableProperty] private string clientType = "";
    [ObservableProperty] private string salt = "";
    [ObservableProperty] private NoteSignatureMode signatureMode;
    [ObservableProperty] private NoteEndpoint endpoint;

    [ObservableProperty] private bool remindersEnabled;
    [ObservableProperty] private string thresholdText = "220";
    [ObservableProperty] private bool busy;
    [ObservableProperty] private string status = "在「账号管理」绑定角色后可刷新便笺。";
    [ObservableProperty] private string apiDetails = "";
    [ObservableProperty] private string dataSource = "等待刷新";
    [ObservableProperty] private string energyDisplay = "— / —";
    [ObservableProperty] private string countdown = "—";
    [ObservableProperty] private string scratchCard = "—";
    [ObservableProperty] private string videoStore = "—";
    [ObservableProperty] private string dailyActivity = "—";
    [ObservableProperty] private string bountyCommission = "—";

    public NoteViewModel(INoteSettingsService settings, INoteApiClient api, INoteNotifier notifier, TimeProvider clock)
    {
        this.settings = settings;
        this.api = api;
        this.notifier = notifier;
        this.clock = clock;
        timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += OnTick;
    }

    public bool CanEdit => !Busy;
    public bool HasSelection => SelectedAccount is not null;
    public bool CanRefresh => CanEdit && HasSelection;
    public bool RequiresSalt => SignatureMode != NoteSignatureMode.None;

    internal void ReloadPreferences()
    {
        initialized = false;
        Initialize();
    }

    public void Initialize()
    {
        try
        {
            var saved = settings.Load();
            if (!initialized)
            {
                appliedReminder = saved.Reminder;
                RemindersEnabled = appliedReminder.Enabled;
                ThresholdText = appliedReminder.Threshold.ToString(CultureInfo.InvariantCulture);
                LoadParameters(saved.ParametersFor(ParameterRegion));
                initialized = true;
            }
            LoadAccounts(saved);
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = ErrorText(error);
        }
    }

    [RelayCommand]
    private void RestoreAutomatic()
    {
        LoadParameters(new NoteApiParameters());
        SaveAdvanced();
    }

    [RelayCommand]
    private void SaveAdvanced()
    {
        try
        {
            settings.SaveParameters(ParameterRegion, new NoteApiParameters
            {
                AppVersion = AppVersion,
                ClientType = ClientType,
                Salt = Salt,
                SignatureMode = SignatureMode,
                Endpoint = Endpoint
            });
            Status = "已保存所选区服的高级接口参数。";
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = ErrorText(error);
        }
    }

    [RelayCommand]
    private void SaveReminder()
    {
        if (!int.TryParse(ThresholdText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var threshold) || threshold <= 0)
        {
            Status = "电量提醒阈值必须为正整数。";
            return;
        }

        try
        {
            var reminder = new NoteReminderSettings { Enabled = RemindersEnabled, Threshold = threshold };
            settings.SaveReminder(reminder);
            if (reminder != appliedReminder)
            {
                reminderShown = false;
            }
            appliedReminder = reminder;
            Status = reminder.Enabled ? $"电量达到 {threshold} 时提醒。" : "已关闭电量提醒。";
            UpdateEnergy();
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = ErrorText(error);
        }
    }

    [RelayCommand]
    private void LoadMock()
    {
        if (Busy)
        {
            return;
        }

        ApiDetails = "";
        Status = "已加载 Mock。默认阈值为 220，示例电量将在约 5 秒后从 219 恢复到 220。";
        reminderShown = false;
        DisplaySnapshot(NoteEnergyClock.Mock(clock.GetUtcNow()));
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        if (!CanRefresh || SelectedAccount is not { } account)
        {
            return;
        }

        Busy = true;
        ApiDetails = "";
        Status = "正在获取实时便笺…";
        try
        {
            var parameters = settings.Load().ParametersFor(account.Region);
            var result = await api.FetchAsync(account, parameters, cancellationToken);
            if (SelectedAccount != account)
            {
                return;
            }
            ApiDetails = FormatDetails(result);
            if (result.IsSuccess)
            {
                Status = $"已刷新 UID {account.Uid} 的便笺。";
                if (snapshot?.IsMock == true)
                {
                    reminderShown = false;
                }
                DisplaySnapshot(result.Snapshot);
            }
            else
            {
                Status = FailureHint(result);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Status = "已取消刷新。";
        }
        catch (OperationCanceledException)
        {
            Status = "便笺请求超时，请稍后重试。";
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = ErrorText(error);
        }
        finally
        {
            Busy = false;
        }
    }

    partial void OnSelectedAccountChanged(NoteAccount? value)
    {
        if (value is not null)
        {
            ParameterRegion = value.Region;
        }
        Status = value is null ? "在「账号管理」绑定角色后可刷新便笺。" : "可刷新所选角色的实时便笺。";
        ApiDetails = "";
        reminderShown = false;
        DisplaySnapshot(null);
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanRefresh));
    }

    partial void OnParameterRegionChanged(NoteRegion value)
    {
        try
        {
            LoadParameters(settings.Load().ParametersFor(value));
        }
        catch (Exception error) when (IsExpectedError(error))
        {
            Status = ErrorText(error);
        }
    }

    partial void OnSignatureModeChanged(NoteSignatureMode value) => OnPropertyChanged(nameof(RequiresSalt));

    partial void OnBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanRefresh));
    }

    private void LoadAccounts(NoteSettings loaded)
    {
        var preferred = configuredAccountId == loaded.SelectedAccountId ? SelectedAccount?.Id : loaded.SelectedAccountId;
        configuredAccountId = loaded.SelectedAccountId;
        if (!Accounts.SequenceEqual(loaded.Accounts))
        {
            Accounts = loaded.Accounts;
        }
        SelectedAccount = Accounts.FirstOrDefault(account => account.Id == preferred)
            ?? Accounts.FirstOrDefault(account => account.Id == configuredAccountId) ?? Accounts.FirstOrDefault();
    }

    private void LoadParameters(NoteApiParameters parameters)
    {
        AppVersion = parameters.AppVersion ?? "";
        ClientType = parameters.ClientType ?? "";
        Salt = parameters.Salt ?? "";
        SignatureMode = parameters.Endpoint == NoteEndpoint.Activity && parameters.SignatureMode == NoteSignatureMode.Ds2 &&
            ClientType.Length == 0 && Salt.Length == 0 ? NoteSignatureMode.None : parameters.SignatureMode;
        Endpoint = parameters.Endpoint;
    }

    private void DisplaySnapshot(NoteSnapshot? value)
    {
        snapshot = value;
        DataSource = value switch
        {
            { IsMock: true } => "Mock 测试数据",
            { } => "依据最近一次实时便笺推算",
            null => "等待刷新"
        };
        ScratchCard = value?.ScratchCard ?? "—";
        VideoStore = value?.VideoStore ?? "—";
        DailyActivity = value?.DailyActivity.Display ?? "—";
        BountyCommission = value?.BountyCommission.Display ?? "—";
        if (value is null)
        {
            timer.Stop();
        }
        else
        {
            timer.Start();
        }
        UpdateEnergy();
    }

    private void OnTick(object? sender, EventArgs e) => UpdateEnergy();

    private void UpdateEnergy()
    {
        var value = snapshot;
        if (value is null)
        {
            EnergyDisplay = "— / —";
            Countdown = "—";
            return;
        }

        var energy = NoteEnergyClock.Project(value, clock.GetUtcNow());
        EnergyDisplay = new NoteProgress(energy.Current, energy.Limit).Display;
        Countdown = energy.RemainingSeconds switch
        {
            null => "—",
            0 => "已回满",
            int seconds => $"{seconds / 3600:00}:{seconds % 3600 / 60:00}:{seconds % 60:00}"
        };

        if (!appliedReminder.Enabled || energy.Current is not int current || current < appliedReminder.Threshold)
        {
            reminderShown = false;
            return;
        }

        if (!reminderShown)
        {
            reminderShown = true;
            notifier.ShowThresholdReached(energy, appliedReminder.Threshold, value.IsMock);
        }
    }

    private static string FormatDetails(NoteApiResult result)
    {
        var lines = new List<string> { $"HTTP {result.HttpStatus}" };
        if (result.Retcode is int code)
        {
            lines.Add($"retcode = {code}");
        }
        if (result.Message is not null)
        {
            lines.Add($"message = {result.Message}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    private static string FailureHint(NoteApiResult result) => result.Retcode switch
    {
        1034 or -3101 => "服务器要求人工验证。请在「账号管理」打开对应官方站点，按页面提示完成验证，再刷新便笺。",
        10001 or -100 or -101 => "登录状态无效或过期，请在「账号管理」重新登录对应站点。",
        -345 => "请求被拒绝。请检查区服和高级接口参数，并留意官方页面的验证提示。",
        null when result.HttpStatus == 404 => "未找到便笺接口。请在高级参数中选择另一条已知接口并保存，再手动刷新。",
        null when result.HttpStatus is < 200 or >= 300 => "便笺接口暂不可用，请核对接口选项或稍后重试。",
        null or 0 => "服务器未返回可识别的便笺数据，请核对接口选项和登录状态。",
        _ => "便笺请求失败。请依据原始错误码和消息核对账号、区服及高级接口参数。"
    };

    private static bool IsExpectedError(Exception error) => error is
        ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException
        or CryptographicException or HttpRequestException or JsonException;

    private static string ErrorText(Exception error) => error switch
    {
        HttpRequestException => "无法连接便笺接口，请检查网络和接口设置。",
        JsonException => "本地便笺配置格式无效。",
        _ => error.Message
    };

    public void Dispose()
    {
        RefreshCommand.Cancel();
        timer.Stop();
        timer.Tick -= OnTick;
    }
}
