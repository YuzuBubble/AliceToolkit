using AliceToolkit.Models;
using AliceToolkit.Services.Notes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AliceToolkit.ViewModels;

public sealed partial class AgentsViewModel(INoteSettingsService settings, INoteApiClient client) : ObservableObject
{
    [ObservableProperty] private IReadOnlyList<NoteAccount> accounts = [];
    [ObservableProperty] private NoteAccount? selectedAccount;
    [ObservableProperty] private IReadOnlyList<OwnedAgent> agents = [];
    [ObservableProperty] private string status = "";
    private int revision;

    public void Reload()
    {
        try
        {
            var notes = settings.Load();
            var selected = SelectedAccount?.Id ?? notes.SelectedAccountId;
            Accounts = notes.Accounts;
            SelectedAccount = Accounts.FirstOrDefault(a => a.Id == selected) ?? Accounts.FirstOrDefault();
            if (SelectedAccount is null) Status = "请先在账号管理绑定游戏角色。";
        }
        catch (Exception e)
        {
            SelectedAccount = null;
            Accounts = [];
            Status = $"读取角色失败。{e.Message}";
        }
    }

    partial void OnSelectedAccountChanged(NoteAccount? value)
    {
        revision++;
        Agents = [];
        Status = value is null ? "请先绑定角色。" : "点击同步读取所选角色的战绩。";
        SyncCommand.NotifyCanExecuteChanged();
    }

    private bool CanSync() => SelectedAccount is not null;

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task SyncAsync(CancellationToken token)
    {
        if (SelectedAccount is not { } account) return;
        var version = ++revision;
        Status = "正在读取代理人…";
        try
        {
            var result = await client.FetchAgentsAsync(account, settings.Load().ParametersFor(account.Region), token);
            if (version != revision) return;
            Agents = result;
            Status = result.Count == 0 ? "战绩暂无代理人。" : $"已同步 {result.Count} 位代理人 · {DateTime.Now:HH:mm}";
        }
        catch (Exception e)
        {
            if (version == revision) Status = e is OperationCanceledException ? "同步取消或超时。" : $"同步失败。{e.Message}";
        }
    }
}
