using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services.Notes;

namespace AliceToolkit.Services;

public interface ISettingsTransferService
{
    Task ExportAsync(string path);
    AppConfig Import(string path);
}

public sealed class SettingsTransferService(IConfigService configs) : ISettingsTransferService
{
    private const string Format = "AliceToolkit.Preferences";
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private static RoleBinding Binding(NoteAccount account) => new(account.Region, account.Uid, account.ServerId.ToLowerInvariant());

    public Task ExportAsync(string path)
    {
        if (Path.GetFullPath(path).Equals(ToolkitDataPaths.ConfigPath, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择其他路径，不能覆盖当前配置。");
        var config = configs.Load();
        var launch = config.Launch;
        var selected = config.Notes.Accounts.FirstOrDefault(a => a.Id == config.Notes.SelectedAccountId);
        var data = new PortableSettings(Format, 1, config.Theme, launch.Mode, launch.PopupWindow,
            launch.UseCustomResolution, launch.ScreenWidth, launch.ScreenHeight, config.Notes.Reminder,
            config.AccountProfiles, config.Notes.Accounts.Select(Binding).ToArray(), selected is null ? null : Binding(selected));
        if (!Dimension(data.Width) || !Dimension(data.Height))
            throw new InvalidDataException("请先保存有效的分辨率。");
        return AtomicJsonFile.WriteAsync(path, data, Options);
    }

    public AppConfig Import(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > 1024 * 1024) throw new InvalidDataException("迁移文件超过 1 MiB。");
        var data = JsonSerializer.Deserialize<PortableSettings>(file, Options);
        if (data is not { Format: Format, Version: 1, Profiles.Items: not null, Roles: not null,
                Reminder.Threshold: > 0 } || !Enum.IsDefined(data.Theme) || !Enum.IsDefined(data.Mode) ||
            !Dimension(data.Width) || !Dimension(data.Height))
            throw new InvalidDataException("迁移格式、分辨率或提醒设置无效。请使用「导出设置与账号」生成的文件。");

        var current = configs.Load();
        var profiles = current.AccountProfiles.Items.ToDictionary(p => p.Id);
        var ids = new HashSet<Guid>();
        foreach (var profile in data.Profiles.Items)
        {
            if (profile == null || profile.Id == Guid.Empty || !ids.Add(profile.Id) ||
                !Enum.IsDefined(profile.Region) || string.IsNullOrWhiteSpace(profile.Remark) ||
                profile.Remark.Any(char.IsControl) || profile.Uid != null && GachaJson.NormalizeUid(profile.Uid) != profile.Uid)
                throw new InvalidDataException("账号档案不完整或重复。");
            profiles[profile.Id] = profile;
        }
        if (data.Profiles.SelectedId is Guid selected && !ids.Contains(selected))
            throw new InvalidDataException("找不到默认档案。");

        var accounts = current.Notes.Accounts.ToDictionary(Binding);
        var roles = new HashSet<RoleBinding>();
        foreach (var role in data.Roles)
        {
            if (role == null || !Enum.IsDefined(role.Region) || !roles.Add(role) ||
                NoteSettingsService.NormalizeRole(role.Uid, role.ServerId) != (role.Uid, role.ServerId) ||
                role.ServerId != role.ServerId.ToLowerInvariant())
                throw new InvalidDataException("社区角色无效或重复。");
            accounts.TryAdd(role, new NoteAccount
            {
                Id = Guid.NewGuid(), Region = role.Region, Uid = role.Uid, ServerId = role.ServerId
            });
        }
        if (data.DefaultRole != null && !roles.Contains(data.DefaultRole))
            throw new InvalidDataException("默认社区角色无效。");
        var updated = current with
        {
            Theme = data.Theme,
            Launch = current.Launch with
            {
                Mode = data.Mode, PopupWindow = data.PopupWindow, UseCustomResolution = data.CustomResolution,
                ScreenWidth = data.Width, ScreenHeight = data.Height
            },
            AccountProfiles = new AccountProfiles
            {
                Items = profiles.Values.ToArray(), SelectedId = data.Profiles.SelectedId ?? current.AccountProfiles.SelectedId
            },
            Notes = current.Notes with
            {
                Accounts = accounts.Values.ToArray(), Reminder = data.Reminder,
                SelectedAccountId = data.DefaultRole == null ? current.Notes.SelectedAccountId : accounts[data.DefaultRole].Id
            }
        };
        configs.Save(updated);
        return updated;
    }

    private static bool Dimension(string value) => value is { Length: > 0 and <= 6 } &&
        value.All(char.IsAsciiDigit) && int.TryParse(value, out var size) && size > 0;
}
