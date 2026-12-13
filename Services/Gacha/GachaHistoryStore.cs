using System.Globalization;
using System.IO;
using System.Text.Json;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Gacha;

public sealed class GachaHistoryStore : IGachaHistoryStore
{
    private readonly string directory;

    public GachaHistoryStore() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZZZToolkit", "Gacha"))
    {
    }

    public GachaHistoryStore(string directory)
    {
        this.directory = Path.GetFullPath(directory);
    }

    public IReadOnlyList<string> ListUids() => !Directory.Exists(directory)
        ? []
        : Directory.EnumerateFiles(directory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(uid => ulong.TryParse(uid, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                && value > 0 && value.ToString(CultureInfo.InvariantCulture) == uid)
            .Select(uid => uid!)
            .OrderBy(uid => uid.Length)
            .ThenBy(uid => uid, StringComparer.Ordinal)
            .ToArray();

    public async Task<GachaAccount?> LoadAsync(string uid, CancellationToken cancellationToken = default)
    {
        uid = GachaJson.NormalizeUid(uid);
        try
        {
            await using var stream = new FileStream(AccountPath(uid), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 64 * 1024, useAsync: true);
            var account = await JsonSerializer.DeserializeAsync<GachaAccount>(stream, GachaJson.Options, cancellationToken)
                .ConfigureAwait(false);
            GachaJson.ValidateAccount(account);
            if (account!.Uid != uid)
            {
                throw new InvalidDataException($"本地档案文件名与记录 UID {uid} 不一致。");
            }
            return account;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    public async Task<GachaMergeResult> MergeAsync(IEnumerable<GachaAccount> accounts, CancellationToken cancellationToken = default)
    {
        var sources = accounts.ToArray();
        foreach (var source in sources)
        {
            GachaJson.ValidateAccount(source);
        }

        Directory.CreateDirectory(directory);
        await using var lease = await AcquireWriteLeaseAsync(cancellationToken).ConfigureAwait(false);
        var updates = new List<GachaAccount>();
        var added = 0;
        var conflicts = 0;
        foreach (var group in sources.GroupBy(source => GachaJson.NormalizeUid(source.Uid), StringComparer.Ordinal))
        {
            var existing = await LoadAsync(group.Key, cancellationToken).ConfigureAwait(false);
            var current = existing ?? new GachaAccount
            {
                Uid = group.Key, Timezone = group.First().Timezone, Lang = group.First().Lang, List = []
            };
            var entries = new Dictionary<string, GachaPull>(StringComparer.Ordinal);
            foreach (var pull in current.List)
            {
                if (!MergePull(entries, pull))
                    throw new InvalidDataException($"已有档案存在冲突 ID {pull.Id}，请备份并核对原文件。");
            }

            var previousCount = entries.Count;
            var language = current.Lang;
            foreach (var source in group)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var delta = current.Timezone - source.Timezone;
                if (entries.Count == 0)
                {
                    language = source.Lang;
                }
                else if (source.List.Count > 0 && source.Lang != language)
                {
                    language = null;
                }

                foreach (var pull in source.List)
                {
                    var normalized = delta == 0 ? pull : pull with
                    {
                        Time = DateTime.ParseExact(pull.Time, GachaJson.TimeFormat, CultureInfo.InvariantCulture)
                            .AddHours(delta).ToString(GachaJson.TimeFormat, CultureInfo.InvariantCulture)
                    };
                    if (!MergePull(entries, normalized)) conflicts++;
                }
            }
            var sorted = entries.Values.OrderBy(pull => pull.Time, StringComparer.Ordinal)
                .ThenBy(GachaJson.NumericId).ToArray();
            updates.Add(current with { Lang = language, List = sorted });
            added += sorted.Length - previousCount;
        }

        cancellationToken.ThrowIfCancellationRequested();
        foreach (var account in updates)
        {
            await GachaJson.WriteAtomicAsync(AccountPath(account.Uid), account, CancellationToken.None).ConfigureAwait(false);
        }
        return new GachaMergeResult(updates.Select(account => account.Uid).ToArray(), added, conflicts);
    }

    private static bool MergePull(IDictionary<string, GachaPull> entries, GachaPull pull)
    {
        var key = GachaJson.NumericId(pull).ToString(CultureInfo.InvariantCulture);
        if (entries.TryGetValue(key, out var previous))
        {
            if (previous.GachaType != pull.GachaType || previous.ItemId != pull.ItemId)
            {
                return false;
            }

            pull = previous with
            {
                GachaId = string.IsNullOrWhiteSpace(previous.GachaId) ? pull.GachaId : previous.GachaId,
                Count = string.IsNullOrWhiteSpace(previous.Count) ? pull.Count : previous.Count,
                Name = string.IsNullOrWhiteSpace(previous.Name) ? pull.Name : previous.Name,
                ItemType = string.IsNullOrWhiteSpace(previous.ItemType) ? pull.ItemType : previous.ItemType,
                RankType = string.IsNullOrWhiteSpace(previous.RankType) ? pull.RankType : previous.RankType
            };
        }
        entries[key] = pull;
        return true;
    }

    private string AccountPath(string uid) => Path.Combine(directory, uid + ".json");

    private async Task<FileStream> AcquireWriteLeaseAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(directory, ".write.lock");
        for (var attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            }
            catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33)
            {
                if (attempt >= 39)
                {
                    throw new IOException("另一个爱丽丝工具箱正在保存调频档案，请稍后重试。", error);
                }
                await Task.Delay(50, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
