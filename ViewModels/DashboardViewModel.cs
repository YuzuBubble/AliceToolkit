using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using AliceToolkit.Services.Gacha;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Wpf.Ui;

namespace AliceToolkit.ViewModels;

public sealed partial class DashboardViewModel(
    LaunchViewModel launch,
    GachaViewModel gacha,
    NoteViewModel notes,
    IGachaHistoryStore history,
    INavigationService navigation) : ObservableObject
{
    private int refreshVersion;

    [ObservableProperty] private string gachaHeadline = "尚无调频档案";
    [ObservableProperty] private string gachaDetail = "同步调频记录或导入 UIGF 档案。";

    public LaunchViewModel Launch => launch;
    public NoteViewModel Notes => notes;

    public async Task RefreshAsync()
    {
        var revision = ++refreshVersion;
        var preferredUid = gacha.SelectedUid;
        try
        {
            var uids = await Task.Run(history.ListUids);
            var uid = preferredUid is not null && uids.Contains(preferredUid, StringComparer.Ordinal)
                ? preferredUid
                : uids.FirstOrDefault();
            var account = uid is null ? null : await history.LoadAsync(uid);
            var summary = account is null ? null : await Task.Run(() => GachaStatistics.Analyze(account)
                .FirstOrDefault(pool => pool.Pool.Code == "2"));
            if (revision != refreshVersion)
            {
                return;
            }

            GachaHeadline = account is null ? "尚无调频档案" : $"已归档 {account.List.Count:N0} 抽";
            GachaDetail = account is null
                ? "同步调频记录或导入 UIGF 档案。"
                : summary?.Pity is null
                    ? $"UID {account.Uid} · 尚无独家频段记录"
                    : $"UID {account.Uid} · 独家已垫 {summary.PityDisplay} 抽";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            if (revision == refreshVersion)
            {
                GachaHeadline = "暂时无法读取档案";
                GachaDetail = "打开调频记录查看档案状态。";
            }
        }
    }

    [RelayCommand]
    private void OpenPage(Type? page)
    {
        if (page is not null && typeof(Page).IsAssignableFrom(page))
        {
            navigation.Navigate(page);
        }
    }
}
