using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using AliceToolkit.Models;
using AliceToolkit.Services.Notes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AliceToolkit.ViewModels;

public sealed partial class CommunityAccountsViewModel(INoteSettingsService settings) : ObservableObject
{
    [ObservableProperty] private IReadOnlyList<NoteAccount> accounts = [];
    [ObservableProperty] private NoteAccount? selectedAccount;
    [ObservableProperty] private string activeAccountDisplay = "尚未绑定站点账号";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string manualUid = "";
    [ObservableProperty] private string manualServerId = "";

    public bool HasSelection => SelectedAccount is not null;

    public void RefreshAccounts()
    {
        try
        {
            LoadAccounts(settings.Load(), SelectedAccount?.Id);
        }
        catch (Exception error) when (IsAccountError(error))
        {
            Status = "无法读取已绑定账号。";
        }
    }

    public bool BindRole(NoteRegion region, CommunityRole role, string cookie) => Bind(region, role.Uid, role.ServerId, cookie);

    public bool BindHoYoLabManually(string cookie)
    {
        if (string.IsNullOrWhiteSpace(cookie))
        {
            Status = "请粘贴 HoYoLAB Cookie 后保存。";
            return false;
        }
        return Bind(NoteRegion.Overseas, ManualUid, ManualServerId, cookie);
    }

    [RelayCommand]
    private void UseSelectedAccount()
    {
        if (SelectedAccount is not { } account)
        {
            return;
        }
        try
        {
            settings.SelectAccount(account.Id);
            LoadAccounts(settings.Load(), account.Id);
            Status = $"已将 UID {account.Uid} 设为默认角色。";
        }
        catch (Exception error) when (IsAccountError(error))
        {
            Status = "无法设为默认角色，请刷新账号列表后重试。";
        }
    }

    public void RemoveAccount(Guid id)
    {
        try
        {
            settings.RemoveAccount(id);
            LoadAccounts(settings.Load(), null);
            Status = "已移除此角色在工具箱里的绑定。";
        }
        catch (Exception error) when (IsAccountError(error))
        {
            Status = "无法移除绑定，请稍后重试。";
        }
    }

    partial void OnSelectedAccountChanged(NoteAccount? value)
    {
        OnPropertyChanged(nameof(HasSelection));
        if (value is { Region: NoteRegion.Overseas })
        {
            ManualUid = value.Uid;
            ManualServerId = value.ServerId;
        }
    }

    private bool Bind(NoteRegion region, string uid, string serverId, string cookie)
    {
        try
        {
            var key = NoteSettingsService.NormalizeRole(uid, serverId);
            var existing = settings.Load().Accounts.FirstOrDefault(account => account.Region == region &&
                account.Uid == key.Uid && string.Equals(account.ServerId, key.ServerId, StringComparison.OrdinalIgnoreCase));
            var account = settings.SaveAccount(existing?.Id, region, key.Uid, key.ServerId, cookie);
            LoadAccounts(settings.Load(), account.Id);
            Status = $"已绑定 UID {account.Uid}，并设为默认角色。";
            return true;
        }
        catch (ArgumentException error)
        {
            Status = error.Message;
            return false;
        }
        catch (Exception error) when (IsAccountError(error))
        {
            Status = "无法加密保存账号绑定，请检查本地配置后重试。";
            return false;
        }
    }

    private void LoadAccounts(NoteSettings saved, Guid? preferred)
    {
        if (!Accounts.SequenceEqual(saved.Accounts))
        {
            Accounts = saved.Accounts;
        }
        var active = Accounts.FirstOrDefault(account => account.Id == saved.SelectedAccountId);
        SelectedAccount = Accounts.FirstOrDefault(account => account.Id == preferred) ?? active ?? Accounts.FirstOrDefault();
        ActiveAccountDisplay = active is not null
            ? $"默认角色 · {active.DisplayName}"
            : Accounts.Count == 0 ? "尚未绑定角色" : "尚未设置默认角色";
    }

    private static bool IsAccountError(Exception error) => error is IOException or UnauthorizedAccessException or
        CryptographicException or JsonException or ArgumentException or InvalidOperationException;
}
