using System.IO;
using System.Text.Json;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Gacha;

public sealed class UigfService : IUigfService
{
    public const string ExportVersion = "v4.2";

    public async Task<IReadOnlyList<GachaAccount>> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 64 * 1024, useAsync: true);
        var document = await JsonSerializer.DeserializeAsync<UigfDocument>(stream, GachaJson.Options, cancellationToken)
            .ConfigureAwait(false);
        return Validate(document).Nap;
    }

    public Task WriteAsync(string path, IReadOnlyList<GachaAccount> accounts, CancellationToken cancellationToken = default)
    {
        var document = new UigfDocument
        {
            Info = new UigfInfo
            {
                ExportTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                ExportApp = "AliceToolkit",
                ExportAppVersion = typeof(UigfService).Assembly.GetName().Version?.ToString(3) ?? "0.0.0",
                Version = ExportVersion
            },
            Nap = accounts
        };
        return GachaJson.WriteAtomicAsync(path, Validate(document), cancellationToken);
    }

    private static UigfDocument Validate(UigfDocument? document)
    {
        if (document?.Info is not { } info ||
            info.Version is not ("v4.0" or "v4.1" or ExportVersion) ||
            string.IsNullOrWhiteSpace(info.ExportApp) || string.IsNullOrWhiteSpace(info.ExportAppVersion) ||
            info.ExportTimestamp < 0)
        {
            throw new InvalidDataException("UIGF 文件的 info 不完整，或版本不是 v4.0、v4.1、v4.2。");
        }

        if (document.Nap is not { Count: > 0 })
        {
            throw new InvalidDataException("文件没有可导入的《绝区零》nap 账号。");
        }

        foreach (var account in document.Nap)
        {
            GachaJson.ValidateAccount(account);
            if (account.List.Any(pull => !GachaPool.SupportsUigf(pull.GachaType)))
            {
                throw new InvalidDataException("UIGF v4.2 的《绝区零》字段仅支持频段 1、2、3、5。");
            }
        }
        return document;
    }
}
