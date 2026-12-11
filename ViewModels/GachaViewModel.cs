using System.IO;
using System.Net.Http;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Services.Gacha;

namespace AliceToolkit.ViewModels;

public sealed partial class GachaViewModel(
    IConfigService configs,
    IGachaCacheReader cache,
    IGachaApiClient api,
    IGachaHistoryStore history,
    IUigfService uigf) : ObservableObject
{
    private GachaAccount? currentAccount;
    private int selectionVersion;
    private Task pendingSelection = Task.CompletedTask;
    private bool initialized;

    [ObservableProperty] private IReadOnlyList<string> uids = [];
    [ObservableProperty] private string? selectedUid;
    [ObservableProperty] private IReadOnlyList<GachaPoolSummary> summaries = [];
    [ObservableProperty] private GachaPoolSummary? selectedPool;
    [ObservableProperty] private string status = "同步调频记录，或导入已有的 UIGF 文件。";
    [ObservableProperty] private bool busy;

    public bool CanOperate => !Busy;
    public bool CanExport => CanOperate && currentAccount is not null && currentAccount.Uid == SelectedUid;

    public async Task InitializeAsync()
    {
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

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task SyncAsync(string? pastedUrl, CancellationToken cancellationToken)
    {
        if (Busy)
        {
            return;
        }

        Busy = true;
        try
        {
            var url = pastedUrl;
            if (url is null)
            {
                Status = "正在复制并读取游戏缓存…";
                url = await cache.ReadLatestLinkAsync(configs.Load().GameExecutablePath, cancellationToken);
            }

            Status = "正在请求调频记录…";
            var progress = new Progress<GachaProgress>(change =>
            {
                if (Busy)
                {
                    Status = $"正在读取{change.Pool}第 {change.Page} 页，已读取 {change.TotalPulls} 条。";
                }
            });
            var account = await api.FetchAsync(url, progress, cancellationToken);
            if (account is null)
            {
                Status = "接口未返回调频记录。";
                return;
            }

            var result = await history.MergeAsync([account], cancellationToken);
            await RefreshUidsAsync(account.Uid);
            if (currentAccount is not null)
            {
                Status = $"已同步 UID {account.Uid}，新增 {result.AddedCount} 条调频记录。";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Status = "同步已取消。";
        }
        catch (OperationCanceledException)
        {
            Status = "调频接口请求超时，请稍后重试。";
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
            await RefreshUidsAsync(result.Uids.FirstOrDefault());
            if (currentAccount is not null)
            {
                Status = $"已合并 {result.Uids.Count} 个 UID，新增 {result.AddedCount} 条调频记录。";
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
            await uigf.WriteAsync(path, [account]);
            Status = $"已导出 UID {account.Uid} 的 {account.List.Count} 条 UIGF v4.2 记录。";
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

    partial void OnSelectedUidChanged(string? value) => pendingSelection = LoadSelectionAsync(value);

    partial void OnBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanOperate));
        OnPropertyChanged(nameof(CanExport));
    }

    private async Task RefreshUidsAsync(string? target)
    {
        Uids = await Task.Run(history.ListUids);
        var selected = target is not null && Uids.Contains(target) ? target : Uids.FirstOrDefault();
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
        OnPropertyChanged(nameof(CanExport));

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
            OnPropertyChanged(nameof(CanExport));
        }
        catch (Exception error) when (IsOperationError(error))
        {
            if (version == selectionVersion)
            {
                Status = DescribeError(error);
            }
        }
    }

    private static bool IsOperationError(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or JsonException
            or HttpRequestException or GachaApiException;

    private static string DescribeError(Exception error) => error switch
    {
        GachaApiException apiError => apiError.Message,
        HttpRequestException { StatusCode: not null } httpError => httpError.Message,
        HttpRequestException => "无法连接调频记录接口，请检查网络后重试。",
        JsonException => "JSON 数据格式无效，请检查 UIGF 版本及必填字段后重试。",
        _ => error.Message
    };
}
