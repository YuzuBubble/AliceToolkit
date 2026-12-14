using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Gacha;

public sealed class GachaApiException(int retcode, string? message = null) : Exception(
    $"调频接口返回 retcode {retcode}。" + SafeMessage(message) + (retcode switch
    {
        -1 => "链接可能已失效。请在游戏内重新打开调频历史，或选择对应国服角色后点击「同步米游社逐抽」。",
        -101 or -100 => "链接已过期或无效，请重新打开游戏内调频历史后再同步。",
        _ => "请核对链接后重试。"
    }))
{
    public int Retcode { get; } = retcode;

    private static string SafeMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 120 ||
            message.Contains("authkey", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("http", StringComparison.OrdinalIgnoreCase) ||
            message.IndexOfAny(['=', '&', '%', '/', '+']) >= 0 || message.Any(char.IsControl)) return "";
        return $"接口消息「{message}」。";
    }
}

public sealed class GachaApiClient : IGachaApiClient, IDisposable
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMilliseconds(425);
    private readonly SemaphoreSlim syncGate = new(1, 1);
    private readonly HttpClient client;
    private long lastRequestStarted;

    public GachaApiClient() : this(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
    }

    public GachaApiClient(HttpMessageHandler handler)
    {
        client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(30),
            MaxResponseContentBufferSize = 1024 * 1024
        };
    }

    public async Task<GachaAccount?> FetchAsync(string url, IProgress<GachaProgress>? progress, CancellationToken cancellationToken)
    {
        var link = GachaLogLink.Parse(url);
        await syncGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var account = await ReadPoolsAsync(link, progress, cancellationToken).ConfigureAwait(false);
            if (account is not null)
            {
                GachaJson.ValidateAccount(account);
            }
            return account;
        }
        finally
        {
            syncGate.Release();
        }
    }

    private async Task<GachaAccount?> ReadPoolsAsync(GachaLogLink link, IProgress<GachaProgress>? progress,
        CancellationToken cancellationToken)
    {
        var pulls = new Dictionary<string, GachaPull>(StringComparer.Ordinal);
        string? uid = null;
        var region = link.Region;
        var language = GachaJson.KnownLanguage(link.Language);
        int? explicitTimezone = null;

        foreach (var pool in GachaPool.All)
        {
            var endId = "0";
            for (var page = 1; ; page++)
            {
                progress?.Report(new GachaProgress(pool.Name, page, pulls.Count));
                using var document = await RequestAsync(link.MakePageUri(pool.Code, page, endId), cancellationToken)
                    .ConfigureAwait(false);
                var data = RequireData(document.RootElement);
                region = ReadText(data, "region") ?? region;
                if (int.TryParse(ReadText(data, "region_time_zone"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset) &&
                    offset is >= -12 and <= 14)
                {
                    explicitTimezone = offset;
                }

                var list = data.GetProperty("list");
                if (list.GetArrayLength() == 0)
                {
                    break;
                }

                GachaPull? last = null;
                foreach (var row in list.EnumerateArray())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (row.ValueKind != JsonValueKind.Object)
                    {
                        throw new InvalidDataException("调频接口返回了无效的记录对象。");
                    }

                    var rowUid = GachaJson.NormalizeUid(ReadText(row, "uid") ?? ReadText(data, "uid"));
                    if (uid is not null && rowUid != uid)
                    {
                        throw new InvalidDataException("同一次同步返回了不同 UID。请重新打开游戏内调频历史并重试。");
                    }
                    uid = rowUid;
                    region = ReadText(row, "region") ?? region;
                    language ??= GachaJson.KnownLanguage(ReadText(row, "lang"));
                    var pull = new GachaPull
                    {
                        Id = ReadText(row, "id") ?? "",
                        GachaType = ReadText(row, "gacha_type") ?? "",
                        ItemId = ReadText(row, "item_id") ?? "",
                        Time = ReadText(row, "time") ?? "",
                        GachaId = ReadText(row, "gacha_id"),
                        Count = ReadText(row, "count"),
                        Name = ReadText(row, "name"),
                        ItemType = ReadText(row, "item_type"),
                        RankType = ReadText(row, "rank_type")
                    };
                    GachaJson.ValidatePull(pull);
                    if (pull.GachaType != pool.Code)
                    {
                        throw new InvalidDataException("调频接口返回了与请求不符的频段，已停止同步。");
                    }

                    pulls.TryAdd(pull.Id, pull);
                    last = pull;
                }

                if (last is null || (endId != "0" &&
                    GachaJson.NumericId(last) >= ulong.Parse(endId, CultureInfo.InvariantCulture)))
                {
                    throw new InvalidDataException("调频接口分页游标未向历史记录推进，已停止同步。");
                }
                endId = last.Id;
            }
        }

        if (uid is null)
        {
            return null;
        }
        return new GachaAccount
        {
            Uid = uid, Timezone = explicitTimezone ?? RegionTimezone(region), Lang = language, List = pulls.Values.ToArray()
        };
    }

    private async Task<JsonDocument> RequestAsync(Uri uri, CancellationToken cancellationToken)
    {
        while (lastRequestStarted != 0 && MinimumInterval - Stopwatch.GetElapsedTime(lastRequestStarted) is { Ticks: > 0 } delay)
        {
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        lastRequestStarted = Stopwatch.GetTimestamp();
        using var response = await client.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            if (response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                try
                {
                    await using var failed = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                    using var document = await JsonDocument.ParseAsync(failed, cancellationToken: cancellationToken).ConfigureAwait(false);
                    CheckRetcode(document.RootElement);
                }
                catch (Exception error) when (error is JsonException or InvalidDataException)
                {
                    // HTTP 错误的非标准响应交给状态码处理。
                }
            }

            var message = response.StatusCode == HttpStatusCode.TooManyRequests
                ? "调频接口请求过于频繁，请稍后重试。"
                : $"调频接口暂不可用（HTTP {(int)response.StatusCode}）。";
            throw new HttpRequestException(message, null, response.StatusCode);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private static JsonElement RequireData(JsonElement root)
    {
        CheckRetcode(root);
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("list", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("调频接口响应缺少记录列表。");
        }
        return data;
    }

    private static void CheckRetcode(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !int.TryParse(ReadText(root, "retcode"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var retcode))
        {
            throw new InvalidDataException("调频接口响应缺少有效的 retcode。");
        }
        if (retcode != 0)
        {
            throw new GachaApiException(retcode, ReadText(root, "message"));
        }
    }

    private static string? ReadText(JsonElement source, string name) => source.TryGetProperty(name, out var value)
        ? value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        }
        : null;

    private static int RegionTimezone(string? region) => region switch
    {
        "prod_gf_cn" or "prod_gf_jp" or "prod_gf_sg" => 8,
        "prod_gf_eu" => 1,
        "prod_gf_us" => -5,
        _ => throw new InvalidDataException("无法确认调频记录的服务器时区，请重新获取完整链接后重试。")
    };

    public void Dispose()
    {
        client.Dispose();
    }
}
