using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Services.Gacha;
using AliceToolkit.Services.Notes;

namespace AliceToolkit.ViewModels;

public sealed partial class GachaViewModel(
    IConfigService configs,
    IGachaCacheReader cache,
    IGachaApiClient api,
    IGachaHistoryStore history,
    IUigfService uigf,
    INoteSettingsService noteSettings,
    IMiYouSheGachaClient miYouShe) : ObservableObject
{
    private static readonly IReadOnlyList<GachaPoolSummary> EmptyOverview =
        GachaPool.All.Select(pool => new GachaPoolSummary(pool, 0, null, false, null, 0, 0, 0, [])).ToArray();

    private GachaAccount? currentAccount;
    private int selectionVersion;
    private Task pendingSelection = Task.CompletedTask;
    private bool initialized;
    private Guid? configuredAccountId;

    [ObservableProperty] private IReadOnlyList<string> uids = [];
    [ObservableProperty] private string? selectedUid;
    [ObservableProperty] private IReadOnlyList<GachaPoolSummary> summaries = [];
    [ObservableProperty] private GachaPoolSummary? selectedPool;
    [ObservableProperty] private IReadOnlyList<NoteAccount> miYouSheAccounts = [];
    [ObservableProperty] private NoteAccount? selectedMiYouSheAccount;
    [ObservableProperty] private MiYouSheTuningStats? officialStats;
    [ObservableProperty] private MiYouShePoolStats? selectedOfficialPool;
    [ObservableProperty] private string officialStatus = "选择国服账号后，可读取米游社的跨版本统计。";
    [ObservableProperty] private string status = "同步调频记录，或导入已有的 UIGF 文件。";
    [ObservableProperty] private bool busy;
    [ObservableProperty] private bool syncing;
    [ObservableProperty] private bool showAllPools;

    public IReadOnlyList<GachaPoolSummary> OverviewPools
    {
        get
        {
            var pools = Summaries.Count == 0 ? EmptyOverview : Summaries;
            return ShowAllPools ? pools : pools.Take(3).ToArray();
        }
    }
    public bool CanOperate => !Busy;
    public bool CanExport => CanOperate && currentAccount is { } account && account.Uid == SelectedUid
        && account.List.Any(pull => GachaPool.SupportsUigf(pull.GachaType));
    public bool CanSyncMiYouShe => CanOperate && SelectedMiYouSheAccount is not null;
    public bool HasLocalArchive => currentAccount is not null;
    public bool HasOfficialStats => OfficialStats is not null;
    public string ArchiveCoverage => currentAccount?.List is { Count: > 0 } list
        ? $"{list.Min(pull => pull.Time)![..10]} 至 {list.Max(pull => pull.Time)![..10]} · {list.Count:N0} 抽"
        : "暂无本地逐抽记录";
    public IReadOnlyList<GachaPull> SelectedRecords => currentAccount is { } account && SelectedPool is { } pool
        ? account.List.Where(pull => pull.GachaType == pool.Pool.Code)
            .OrderByDescending(pull => pull.Time, StringComparer.Ordinal).ThenByDescending(GachaJson.NumericId).ToArray()
        : [];
    public string MiYouSheAccountHint => MiYouSheAccounts.Count == 0
        ? "在「账号管理」绑定国服角色后，即可同步。"
        : "按所选米游社角色的 UID 合并。不同 UID 会分别保存。";

    public async Task InitializeAsync()
    {
        RefreshMiYouSheAccounts();
        if (initialized)
        {
            return;
        }

        initialized = true;
        try
        {
            await RefreshUidsAsync(SelectedUid);
        }
        catch (Exception error) when (IsOperationError(error))
        {
            initialized = false;
            Status = DescribeError(error);
        }
    }

    [RelayCommand]
    private Task SyncAsync(string? pastedUrl, CancellationToken cancellationToken) =>
        RunSyncAsync(async token =>
        {
            var url = pastedUrl;
            if (url is null)
            {
                Status = "正在复制并读取游戏缓存…";
                url = await cache.ReadLatestLinkAsync(configs.Load().GameExecutablePath, token);
            }

            var link = GachaLogLink.Parse(url);
            var source = pastedUrl is null ? "游戏缓存" : "手动链接";
            Status = $"正在读取{source}…{link.TimeHint}";
            try
            {
                var account = await api.FetchAsync(url, ReportPullProgress(), token);
                await MergePulledAccountAsync(account, token);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                Status = $"{source} · {link.TimeHint}调频请求超时。请稍后再试，国服可改用「同步米游社逐抽」。";
            }
            catch (Exception error) when (error is GachaApiException or HttpRequestException)
            {
                Status = $"{source} · {link.TimeHint}{DescribeError(error)}";
                if (error is HttpRequestException) Status += "国服可改用「同步米游社逐抽」。";
            }
        }, cancellationToken);

    [RelayCommand]
    private Task SyncMiYouSheAsync(CancellationToken cancellationToken) =>
        RunSyncAsync(async token =>
        {
            if (SelectedMiYouSheAccount is not { } role)
            {
                Status = "请先选择国服米游社账号。";
                return;
            }
            Status = "正在从米游社战绩读取逐抽记录…";
            var parameters = noteSettings.Load().ParametersFor(NoteRegion.Mainland);
            var account = await miYouShe.ReadPullsAsync(role, parameters.AppVersion, ReportPullProgress(), token);
            await MergePulledAccountAsync(account, token);
        }, cancellationToken);

    [RelayCommand]
    private Task RefreshOfficialStatsAsync(CancellationToken cancellationToken) =>
        RunSyncAsync(async token =>
        {
            if (SelectedMiYouSheAccount is not { } role)
            {
                OfficialStatus = "请先选择国服米游社账号。";
                return;
            }

            var preferredPool = SelectedOfficialPool?.Pool.Code;
            var progress = new Progress<string>(message =>
            {
                if (Syncing)
                {
                    OfficialStatus = message;
                }
            });
            OfficialStatus = "正在读取米游社长期调频统计…";
            var stats = await miYouShe.ReadTuningStatsAsync(role, progress, token);
            OfficialStats = stats;
            SelectedOfficialPool = stats.Pools.FirstOrDefault(pool => pool.Pool.Code == preferredPool) ?? stats.Pools.FirstOrDefault();
            OfficialStatus = $"米游社返回的版本范围截至 {stats.GameVersion} · 更新于 {stats.FetchedAt:HH:mm}";
        }, cancellationToken, official: true);

    [RelayCommand]
    private void CancelSync()
    {
        SyncCommand.Cancel();
        SyncMiYouSheCommand.Cancel();
        RefreshOfficialStatsCommand.Cancel();
    }

    private void RefreshMiYouSheAccounts()
    {
        if (Busy)
        {
            return;
        }

        try
        {
            var settings = noteSettings.Load();
            var selectedId = configuredAccountId == settings.SelectedAccountId
                ? SelectedMiYouSheAccount?.Id : settings.SelectedAccountId;
            configuredAccountId = settings.SelectedAccountId;
            var available = settings.Accounts.Where(account => account.Region == NoteRegion.Mainland &&
                !string.IsNullOrEmpty(account.ProtectedCookie)).ToArray();
            if (!MiYouSheAccounts.SequenceEqual(available))
            {
                MiYouSheAccounts = available;
            }
            SelectedMiYouSheAccount = available.FirstOrDefault(account => account.Id == selectedId)
                ?? available.FirstOrDefault(account => account.Uid == SelectedUid)
                ?? available.FirstOrDefault(account => account.Id == settings.SelectedAccountId)
                ?? available.FirstOrDefault();
            if (OfficialStats is { } stats && stats.Uid != SelectedMiYouSheAccount?.Uid)
            {
                ClearOfficialStats();
            }
        }
        catch (Exception error) when (IsOperationError(error))
        {
            OfficialStatus = DescribeError(error);
        }
    }

    private async Task RunSyncAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken, bool official = false)
    {
        if (Busy)
        {
            return;
        }

        Busy = true;
        Syncing = true;
        try
        {
            await action(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            SetStatus("同步已取消。");
        }
        catch (OperationCanceledException)
        {
            SetStatus("调频接口请求超时，请稍后重试。");
        }
        catch (Exception error) when (IsOperationError(error))
        {
            SetStatus(DescribeError(error));
        }
        finally
        {
            Syncing = false;
            Busy = false;
        }

        void SetStatus(string message)
        {
            if (official)
            {
                OfficialStatus = message;
            }
            else
            {
                Status = message;
            }
        }
    }

    private IProgress<GachaProgress> ReportPullProgress() => new Progress<GachaProgress>(change =>
    {
        if (Syncing)
        {
            Status = $"正在读取{change.Pool}第 {change.Page} 页，已读取 {change.TotalPulls} 条。";
        }
    });

    private async Task MergePulledAccountAsync(GachaAccount? account, CancellationToken cancellationToken)
    {
        if (account is not { List.Count: > 0 })
        {
            Status = "接口未返回调频记录。";
            return;
        }
        var result = await history.MergeAsync([account], cancellationToken);
        await RefreshUidsAsync(account.Uid);
        if (currentAccount is not null)
        {
            Status = $"UID {account.Uid} 已合并，新增 {result.AddedCount:N0} 条，共 {currentAccount.List.Count:N0} 条。" + ConflictHint(result);
        }
    }

    [RelayCommand]
    private async Task ImportFileAsync(string? path)
    {
        if (Busy || string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        Busy = true;
        Status = "正在验证 UIGF 文件…";
        try
        {
            var accounts = await uigf.ReadAsync(path);
            var result = await history.MergeAsync(accounts);
            await RefreshUidsAsync(result.Uids.Contains(SelectedUid) ? SelectedUid : result.Uids.FirstOrDefault());
            if (currentAccount is not null)
            {
                Status = $"已合并 {result.Uids.Count} 个 UID，新增 {result.AddedCount} 条调频记录。" + ConflictHint(result);
            }
        }
        catch (Exception error) when (IsOperationError(error))
        {
            Status = DescribeError(error);
        }
        finally
        {
            Busy = false;
        }
    }

    [RelayCommand]
    private async Task ExportFileAsync(string? path)
    {
        if (!CanExport || currentAccount is not { } account || string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        Busy = true;
        try
        {
            var compatible = account.List.Where(pull => GachaPool.SupportsUigf(pull.GachaType)).ToArray();
            await uigf.WriteAsync(path, [account with { List = compatible }]);
            var remaining = account.List.Count - compatible.Length;
            Status = $"已导出 {compatible.Length:N0} 条 UIGF v4.2 记录。" +
                (remaining == 0 ? "" : $"独家重映／音擎回响的 {remaining:N0} 条记录保留在本地档案。");
        }
        catch (Exception error) when (IsOperationError(error))
        {
            Status = DescribeError(error);
        }
        finally
        {
            Busy = false;
        }
    }

    partial void OnSelectedUidChanged(string? value)
    {
        if (value != null && MiYouSheAccounts.FirstOrDefault(role => role.Uid == value) is { } match)
            SelectedMiYouSheAccount = match;
        pendingSelection = LoadSelectionAsync(value);
    }
    partial void OnSelectedPoolChanged(GachaPoolSummary? value) => OnPropertyChanged(nameof(SelectedRecords));
    partial void OnSummariesChanged(IReadOnlyList<GachaPoolSummary> value) => OnPropertyChanged(nameof(OverviewPools));
    partial void OnShowAllPoolsChanged(bool value) => OnPropertyChanged(nameof(OverviewPools));
    partial void OnOfficialStatsChanged(MiYouSheTuningStats? value) => OnPropertyChanged(nameof(HasOfficialStats));
    partial void OnMiYouSheAccountsChanged(IReadOnlyList<NoteAccount> value) => OnPropertyChanged(nameof(MiYouSheAccountHint));

    partial void OnSelectedMiYouSheAccountChanged(NoteAccount? value)
    {
        OnPropertyChanged(nameof(CanSyncMiYouShe));
        if (OfficialStats is { } stats && value is not null && value.Uid != stats.Uid)
        {
            ClearOfficialStats();
        }
    }

    private void ClearOfficialStats()
    {
        OfficialStats = null;
        SelectedOfficialPool = null;
        OfficialStatus = "选择国服账号后，可读取米游社的跨版本统计。";
    }

    partial void OnBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanOperate));
        OnPropertyChanged(nameof(CanExport));
        OnPropertyChanged(nameof(CanSyncMiYouShe));
    }

    private static string ConflictHint(GachaMergeResult result) => result.Conflicts == 0 ? "" :
        $" 已保留 {result.Conflicts} 条同 ID 但频段或物品不同的原记录，请核对来源。";

    private async Task RefreshUidsAsync(string? target)
    {
        var available = await Task.Run(history.ListUids);
        if (!Uids.SequenceEqual(available))
        {
            Uids = available;
        }
        var selected = target is not null && available.Contains(target) ? target : available.FirstOrDefault();
        if (SelectedUid == selected)
        {
            pendingSelection = LoadSelectionAsync(selected);
        }
        else
        {
            SelectedUid = selected;
        }
        await pendingSelection;
    }

    private async Task LoadSelectionAsync(string? uid)
    {
        var version = ++selectionVersion;
        var previousPool = SelectedPool?.Pool.Code;
        currentAccount = null;
        Summaries = [];
        SelectedPool = null;
        NotifyArchive();

        if (uid is null)
        {
            return;
        }

        try
        {
            var account = await history.LoadAsync(uid);
            var stats = account is null ? [] : await Task.Run(() => GachaStatistics.Analyze(account));
            if (version != selectionVersion)
            {
                return;
            }

            currentAccount = account;
            Summaries = stats;
            SelectedPool = stats.FirstOrDefault(summary => summary.Pool.Code == previousPool) ?? stats.FirstOrDefault();
            NotifyArchive();
        }
        catch (Exception error) when (IsOperationError(error))
        {
            if (version == selectionVersion)
            {
                Status = DescribeError(error);
            }
        }
    }

    private void NotifyArchive()
    {
        OnPropertyChanged(nameof(CanExport));
        OnPropertyChanged(nameof(HasLocalArchive));
        OnPropertyChanged(nameof(ArchiveCoverage));
        OnPropertyChanged(nameof(SelectedRecords));
    }

    private static bool IsOperationError(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or JsonException
            or HttpRequestException or GachaApiException or MiYouSheGachaException or CryptographicException;

    private static string DescribeError(Exception error) => error switch
    {
        GachaApiException apiError => apiError.Message,
        MiYouSheGachaException miHoYoError => miHoYoError.Message,
        HttpRequestException { StatusCode: not null } httpError => httpError.Message,
        HttpRequestException => "无法连接调频记录接口，请检查网络后重试。",
        JsonException => "JSON 数据格式无效，请检查 UIGF 版本及必填字段后重试。",
        _ => error.Message
    };
}
