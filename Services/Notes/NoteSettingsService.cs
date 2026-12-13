using System.Globalization;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Notes;

public sealed class NoteSettingsService(IConfigService configService, INoteCookieProtector protector) : INoteSettingsService
{
    public NoteSettings Load() => GetSettings(configService.Load());

    public NoteAccount SaveAccount(Guid? id, NoteRegion region, string uid, string serverId, string? cookie)
    {
        var key = NormalizeRole(uid, serverId);
        var config = configService.Load();
        var settings = GetSettings(config);
        var existing = id is null ? null : settings.Accounts.FirstOrDefault(account => account.Id == id);
        if (id.HasValue && existing is null)
        {
            throw new InvalidOperationException("选中的账号已不存在，请刷新账号列表后重试。");
        }

        if (settings.Accounts.Any(account => account.Id != id && account.Region == region && account.Uid == key.Uid
            && string.Equals(account.ServerId, key.ServerId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("该区服的 UID 已绑定，请选择已有账号后更新。");
        }

        var suppliedCookie = cookie?.Trim();
        string protectedCookie;
        if (string.IsNullOrEmpty(suppliedCookie))
        {
            if (existing is null || existing.Region != region || string.IsNullOrEmpty(existing.ProtectedCookie))
            {
                throw new ArgumentException("新增账号或切换国服／国际服时，请粘贴对应站点的 Cookie。");
            }
            protectedCookie = existing.ProtectedCookie;
        }
        else
        {
            protectedCookie = protector.Protect(NormalizeCookie(suppliedCookie));
        }

        var saved = new NoteAccount
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            Region = region,
            Uid = key.Uid,
            ServerId = key.ServerId,
            ProtectedCookie = protectedCookie
        };
        var accounts = existing is null
            ? [.. settings.Accounts, saved]
            : settings.Accounts.Select(account => account.Id == saved.Id ? saved : account).ToArray();
        configService.Save(config with { Notes = settings with { Accounts = accounts, SelectedAccountId = saved.Id } });
        return saved;
    }

    public void SelectAccount(Guid id)
    {
        var config = configService.Load();
        var settings = GetSettings(config);
        if (!settings.Accounts.Any(account => account.Id == id))
        {
            throw new InvalidOperationException("选中的账号已不存在，请刷新账号列表后重试。");
        }
        if (settings.SelectedAccountId != id)
        {
            configService.Save(config with { Notes = settings with { SelectedAccountId = id } });
        }
    }

    public void RemoveAccount(Guid id)
    {
        var config = configService.Load();
        var settings = GetSettings(config);
        var accounts = settings.Accounts.Where(account => account.Id != id).ToArray();
        var selected = settings.SelectedAccountId == id ? accounts.FirstOrDefault()?.Id : settings.SelectedAccountId;
        configService.Save(config with { Notes = settings with { Accounts = accounts, SelectedAccountId = selected } });
    }

    public void SaveParameters(NoteRegion region, NoteApiParameters parameters)
    {
        var normalized = NormalizeParameters(parameters);
        var config = configService.Load();
        var settings = GetSettings(config);
        var updated = region == NoteRegion.Mainland
            ? settings with { Mainland = normalized }
            : settings with { Overseas = normalized };
        configService.Save(config with { Notes = updated });
    }

    public void SaveReminder(NoteReminderSettings reminder)
    {
        if (reminder.Threshold <= 0)
        {
            throw new ArgumentException("电量提醒阈值必须为正整数。");
        }

        var config = configService.Load();
        configService.Save(config with { Notes = GetSettings(config) with { Reminder = reminder } });
    }

    internal static (string Uid, string ServerId) NormalizeRole(string? uid, string? serverId)
    {
        if (!ulong.TryParse(uid?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number == 0)
        {
            throw new ArgumentException("UID 必须是正整数。");
        }

        var server = serverId?.Trim();
        if (string.IsNullOrEmpty(server) || !server.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
        {
            throw new ArgumentException("请填写正确的 Server ID，例如 prod_gf_cn。");
        }
        return (number.ToString(CultureInfo.InvariantCulture), server);
    }

    internal static string NormalizeCookie(string cookie)
    {
        if (cookie.Any(char.IsControl))
        {
            throw new ArgumentException("请粘贴一行 Cookie 标头值。");
        }
        var value = cookie.Trim();
        if (value.StartsWith("Cookie:", StringComparison.OrdinalIgnoreCase))
        {
            value = value["Cookie:".Length..].Trim();
        }
        if (value.Length == 0 || !value.Contains('=') || value.Any(c => !char.IsAscii(c)))
        {
            throw new ArgumentException("Cookie 格式无效，请粘贴对应站点的 Cookie 标头值。");
        }
        return value;
    }

    internal static NoteApiParameters NormalizeParameters(NoteApiParameters parameters)
    {
        var version = parameters.AppVersion?.Trim() ?? "";
        var client = parameters.ClientType?.Trim() ?? "";
        var salt = parameters.Salt?.Trim() ?? "";
        if (version.Any(c => c is < '!' or > '~') || client.Any(c => !char.IsAsciiDigit(c)) ||
            salt.Any(char.IsControl) || !Enum.IsDefined(parameters.SignatureMode) || !Enum.IsDefined(parameters.Endpoint))
        {
            throw new ArgumentException("高级参数格式无效。请检查 App 版本、数字形式的 Client Type 和 Salt。");
        }
        return parameters with { AppVersion = version, ClientType = client, Salt = salt };
    }

    private static NoteSettings GetSettings(AppConfig config)
    {
        var settings = config.Notes ?? new NoteSettings();
        return settings with
        {
            Accounts = settings.Accounts ?? [],
            Reminder = settings.Reminder ?? new NoteReminderSettings()
        };
    }
}
