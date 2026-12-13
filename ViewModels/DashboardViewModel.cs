using System.ComponentModel;
using System.IO;
using System.Text.Json;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Services.Gacha;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AliceToolkit.ViewModels;

public sealed partial class DashboardViewModel(
    LaunchViewModel launch,
    GachaViewModel gacha,
    NoteViewModel notes,
    AccountViewModel localAccounts,
    IGachaHistoryStore history,
    ILauncherService launcher) : ObservableObject
{
    private int refreshVersion;

    [ObservableProperty] private IReadOnlyList<GachaPoolSummary> gachaPools = [];
    [ObservableProperty] private string gachaStatus = "暂无本地调频记录";
    [ObservableProperty] private string gameStatus = "检查中";
    [ObservableProperty] private bool gameRunning;

    public LaunchViewModel Launch => launch;

    public NoteViewModel Notes => notes;

    public AccountViewModel LocalAccounts => localAccounts;

    public async Task RefreshAsync()
    {
        var revision = ++refreshVersion;
        try
        {
            var preferredUid = gacha.SelectedUid;
            var uids = await Task.Run(history.ListUids);
            var uid = preferredUid is not null && uids.Contains(preferredUid, StringComparer.Ordinal)
                ? preferredUid
                : uids.FirstOrDefault();
            var account = uid is null ? null : await history.LoadAsync(uid);
            var pools = account is null ? [] : await Task.Run(() => GachaStatistics.Analyze(account));

            if (revision == refreshVersion)
            {
                GachaPools = pools;
                GachaStatus = account is null ? "暂无本地调频记录" : $"UID {account.Uid}";
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            if (revision == refreshVersion)
            {
                GachaPools = [];
                GachaStatus = "无法读取调频档案";
            }
        }
    }

    public async Task RefreshGameStatusAsync()
    {
        try
        {
            GameRunning = await Task.Run(launcher.IsGameRunning);
            GameStatus = GameRunning ? "运行中" : "未运行";
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            GameRunning = false;
            GameStatus = "状态未知";
        }
    }
}
