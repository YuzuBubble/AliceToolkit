using System.Globalization;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

public sealed class AccountProfileService(IConfigService configs) : IAccountProfileService
{
    public AccountProfiles Load() => Read(configs.Load());

    public LocalAccountProfile Save(Guid? id, NoteRegion region, string remark, string? uid)
    {
        var name = remark.Trim();
        if (name.Length == 0 || name.Any(char.IsControl))
        {
            throw new ArgumentException("请输入账号档案备注。");
        }

        if (!Enum.IsDefined(region))
        {
            throw new ArgumentException("请选择有效的区服。");
        }

        var profile = new LocalAccountProfile
        {
            Id = id ?? Guid.NewGuid(),
            Region = region,
            Remark = name,
            Uid = NormalizeUid(uid)
        };
        var config = configs.Load();
        var existing = Read(config);
        if (id.HasValue && !existing.Items.Any(item => item.Id == id))
        {
            throw new InvalidOperationException("该档案已删除，请重新选择。");
        }

        var items = id.HasValue
            ? existing.Items.Select(item => item.Id == id ? profile : item).ToArray()
            : [.. existing.Items, profile];
        configs.Save(config with { AccountProfiles = existing with { Items = items, SelectedId = profile.Id } });
        return profile;
    }

    public void Select(Guid id)
    {
        var config = configs.Load();
        var existing = Read(config);
        if (!existing.Items.Any(item => item.Id == id))
        {
            throw new InvalidOperationException("该档案已删除，请重新选择。");
        }

        configs.Save(config with { AccountProfiles = existing with { SelectedId = id } });
    }

    public void Remove(Guid id)
    {
        var config = configs.Load();
        var existing = Read(config);
        var items = existing.Items.Where(profile => profile.Id != id).ToArray();
        var selected = existing.SelectedId == id ? items.FirstOrDefault()?.Id : existing.SelectedId;
        configs.Save(config with { AccountProfiles = existing with { Items = items, SelectedId = selected } });
    }

    private static AccountProfiles Read(AppConfig config)
    {
        var profiles = config.AccountProfiles ?? new AccountProfiles();
        return profiles with { Items = profiles.Items ?? [] };
    }

    private static string? NormalizeUid(string? uid)
    {
        if (string.IsNullOrWhiteSpace(uid))
        {
            return null;
        }

        if (!ulong.TryParse(uid.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number == 0)
        {
            throw new ArgumentException("UID 应为正整数，也可以留空。");
        }
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
