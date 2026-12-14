using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services.Notes;

namespace AliceToolkit.Services.Gacha;

public sealed class MiYouSheGachaClient : IMiYouSheGachaClient, IDisposable
{
    private const string RecordApi = "https://api-takumi-record.mihoyo.com/event/game_record_zzz/api/zzz/gacha_record";
    private const string TuningApi = "https://act-api-takumi.mihoyo.com/event/nap_gacha_record/api/zzz/";
    private const string TuningPage = "https://act.mihoyo.com/zzz/event/gacha-record/index.html";
    private static readonly TimeSpan RequestInterval = TimeSpan.FromMilliseconds(425);
    private static readonly IReadOnlyDictionary<string, string> TuningPoolCodes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["GACHA_TYPE_CHARACTER_UP"] = "2",
        ["GACHA_TYPE_WEAPON_UP"] = "3",
        ["GACHA_TYPE_PERMANENT"] = "1",
        ["GACHA_TYPE_BANGBOO"] = "5",
        ["GACHA_TYPE_CHARACTER_RETURN"] = "102",
        ["GACHA_TYPE_WEAPON_RETURN"] = "103"
    };

    private readonly INoteCookieProtector protector;
    private readonly HttpClient http;
    private readonly SemaphoreSlim gate = new(1, 1);
    private long lastRequest;

    public MiYouSheGachaClient(INoteCookieProtector protector)
        : this(protector, new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
    }

    public MiYouSheGachaClient(INoteCookieProtector protector, HttpMessageHandler handler)
    {
        this.protector = protector;
        http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(25),
            MaxResponseContentBufferSize = 4 * 1024 * 1024
        };
    }

    public async Task<GachaAccount> ReadPullsAsync(
        NoteAccount account, string? appVersion, IProgress<GachaProgress>? progress, CancellationToken cancellationToken)
    {
        var role = ReadRole(account);
        appVersion = string.IsNullOrWhiteSpace(appVersion) ? RecordDefaults.MainlandVersion : appVersion.Trim();
        if (appVersion is not null && appVersion.Any(c => c is < '!' or > '~'))
        {
            throw new ArgumentException("请在实时便笺的国服高级接口参数中检查 App 版本。");
        }

        var pulls = new List<GachaPull>();
        foreach (var pool in GachaPool.All)
        {
            string? cursor = null;
            for (var page = 1; ; page++)
            {
                progress?.Report(new(pool.Name, page, pulls.Count));
                var arguments = new List<(string, string)> { ("gacha_type", pool.Code) };
                if (cursor is not null)
                {
                    arguments.Add(("end_id", cursor));
                }
                using var document = await ReadAsync(RecordApi, role, arguments, appVersion, cancellationToken).ConfigureAwait(false);
                var data = document.RootElement.GetProperty("data");
                var more = data.TryGetProperty("has_more", out var hasMore) ? hasMore.ValueKind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => throw new InvalidDataException("米游社分页标记无效。")
                } : false;
                if (!more && data.TryGetProperty("gacha_item_list", out var empty) && empty.ValueKind == JsonValueKind.Null)
                    break;
                var items = RequireArray(data, "gacha_item_list");
                var responseUid = Text(data, "uid");
                if (responseUid is not null && GachaJson.NormalizeUid(responseUid) != role.Uid)
                {
                    throw new InvalidDataException("米游社返回的调频记录 UID 与已选角色不一致。");
                }

                GachaPull? last = null;
                foreach (var row in items.EnumerateArray())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var rowUid = Text(row, "uid");
                    if (rowUid is not null && GachaJson.NormalizeUid(rowUid) != role.Uid)
                    {
                        throw new InvalidDataException("米游社逐抽列表包含另一个 UID，已停止同步。");
                    }
                    last = ReadPull(row, pool);
                    pulls.Add(last);
                }
                if (!more)
                {
                    break;
                }
                if (last is null || cursor is not null && GachaJson.NumericId(last) >= ulong.Parse(cursor, CultureInfo.InvariantCulture))
                {
                    throw new InvalidDataException("米游社返回的分页游标没有推进，已停止同步。");
                }
                cursor = last.Id;
            }
        }
        return new GachaAccount { Uid = role.Uid, Timezone = 8, Lang = "zh-cn", List = pulls };
    }

    public async Task<MiYouSheTuningStats> ReadTuningStatsAsync(
        NoteAccount account, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        var role = ReadRole(account);
        progress?.Report("正在读取米游社长期调频总览…");
        using var document = await ReadAsync(TuningApi + "index", role, [], null, cancellationToken).ConfigureAwait(false);
        var overview = document.RootElement.GetProperty("data");
        var gameVersion = Text(overview, "cur_ver");
        if (string.IsNullOrWhiteSpace(gameVersion))
        {
            throw new InvalidDataException("米游社长期调频总览缺少版本信息。");
        }
        var types = RequireArray(overview, "type_stats").EnumerateArray()
            .Select(row => (Code: TuningPoolCodes.GetValueOrDefault(Text(row, "gacha_type") ?? ""), Row: row))
            .Where(row => row.Code is not null)
            .ToLookup(row => row.Code!, row => row.Row, StringComparer.Ordinal);
        var pools = new List<MiYouShePoolStats>();
        foreach (var pool in GachaPool.All)
        {
            var rows = types[pool.Code].ToArray();
            if (rows.Length == 0)
            {
                continue;
            }
            if (rows.Length > 1)
            {
                throw new InvalidDataException($"米游社返回了重复的{pool.Name}统计。");
            }
            var row = rows[0];
            var total = NonNegative(row, "total_count") ?? throw new InvalidDataException($"米游社{pool.Name}缺少总抽数。");
            var sCount = NonNegative(row, "s_count") ?? throw new InvalidDataException($"米游社{pool.Name}缺少 S 级数量。");
            if (sCount > total)
            {
                throw new InvalidDataException($"米游社{pool.Name}的 S 级数量超过总抽数。");
            }

            progress?.Report($"正在读取米游社{pool.Name}的 S 级明细…");
            HistoricSightings sightings = sCount == 0
                ? new([], true)
                : await ReadHistoricSightingsAsync(role, pool, row, gameVersion, sCount, cancellationToken).ConfigureAwait(false);
            pools.Add(new(pool, total, sCount, NonNegative(row, "next_s_cur_times"),
                NonNegative(row, "new_s_max_times"), sightings.Items, sightings.IsComplete));
        }
        if (pools.Count == 0)
        {
            throw new InvalidDataException("米游社未返回可识别的频段统计。");
        }
        return new(role.Uid, gameVersion, DateTimeOffset.Now, pools);
    }

    private async Task<HistoricSightings> ReadHistoricSightingsAsync(
        Role role, GachaPool pool, JsonElement row, string currentVersion, int expectedCount, CancellationToken cancellationToken)
    {
        var periods = new List<IReadOnlyList<OfficialSighting>>();
        using (var current = await ReadAsync(TuningApi + "cur_pool_stat", role, [("gacha_type", pool.Code)], null, cancellationToken)
            .ConfigureAwait(false))
        {
            AddPeriods(current.RootElement, periods);
        }
        if (row.TryGetProperty("has_data_vers", out var versionList) && versionList.ValueKind == JsonValueKind.Array)
        {
            var versions = versionList.EnumerateArray()
                .Where(value => value.ValueKind is JsonValueKind.String or JsonValueKind.Number)
                .Select(value => value.ToString())
                .Where(version => version.Length > 0 && version != currentVersion)
                .Distinct(StringComparer.Ordinal);
            foreach (var group in versions.Chunk(8))
            {
                using var historic = await ReadAsync(TuningApi + "hist_pool_stat", role,
                    [("gacha_type", pool.Code), ("vers", string.Join(',', group))], null, cancellationToken).ConfigureAwait(false);
                AddPeriods(historic.RootElement, periods);
            }
        }

        var recorded = periods.SelectMany(period => period).ToArray();
        var distinctAcrossPeriods = periods
            .SelectMany(period => period.GroupBy(item => item.Key).Select(group => (group.Key, Items: group.ToArray())))
            .GroupBy(entry => entry.Key)
            .SelectMany(group => group.MaxBy(entry => entry.Items.Length).Items)
            .ToArray();
        var records = recorded.Length == expectedCount ? recorded : distinctAcrossPeriods;
        var sightings = records.OrderByDescending(item => item.Key.Time)
            .ThenByDescending(item => ulong.TryParse(item.Key.Order, NumberStyles.None, CultureInfo.InvariantCulture, out var order) ? order : 0)
            .Select(item => item.Sighting).ToArray();
        return new(sightings, sightings.Length == expectedCount);
    }

    private static void AddPeriods(JsonElement envelope, ICollection<IReadOnlyList<OfficialSighting>> periods)
    {
        foreach (var period in RequireArray(envelope.GetProperty("data"), "list").EnumerateArray())
        {
            if (period.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("米游社长期调频响应包含无效分期记录。");
            }
            if (!period.TryGetProperty("cur_records", out var list) || list.ValueKind == JsonValueKind.Null)
            {
                continue;
            }
            var items = new List<OfficialSighting>();
            foreach (var record in RequireArray(period, "cur_records").EnumerateArray())
            {
                var id = Text(record, "item_id");
                var count = NonNegative(record, "count");
                if (string.IsNullOrWhiteSpace(id) || id == "0" || Text(record, "rarity") != "S" || count is not > 0 ||
                    !long.TryParse(Text(record, "record_time"), NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp) ||
                    timestamp <= 0)
                {
                    continue;
                }
                try
                {
                    var time = (timestamp >= 100_000_000_000
                        ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp)
                        : DateTimeOffset.FromUnixTimeSeconds(timestamp)).ToOffset(TimeSpan.FromHours(8));
                    items.Add(new((id, time, Text(record, "sort") ?? "", count.Value),
                        new(time.ToString(GachaJson.TimeFormat, CultureInfo.InvariantCulture), Text(record, "name") ?? $"物品 {id}", count.Value, true)));
                }
                catch (ArgumentOutOfRangeException)
                {
                    // 跳过无效时间，保留分池汇总并提示明细不完整。
                }
            }
            periods.Add(items);
        }
    }

    private async Task<JsonDocument> ReadAsync(
        string endpoint, Role role, IEnumerable<(string Key, string Value)> parameters, string? appVersion, CancellationToken token)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (lastRequest != 0 && RequestInterval - Stopwatch.GetElapsedTime(lastRequest) is { Ticks: > 0 } delay)
            {
                await Task.Delay(delay, token).ConfigureAwait(false);
            }
            (string Key, string Value)[] roleQuery = [("uid", role.Uid), ("region", role.Region)];
            var query = string.Join('&', roleQuery.Concat(parameters)
                .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint + "?" + query);
            var isTuning = endpoint.StartsWith(TuningApi, StringComparison.Ordinal);
            request.Headers.Referrer = new Uri(isTuning ? TuningPage : "https://act.mihoyo.com/");
            request.Headers.Add("Cookie", role.Cookie);
            request.Headers.Accept.ParseAdd("application/json");
            if (isTuning)
            {
                request.Headers.Add("Origin", "https://act.mihoyo.com");
            }
            if (appVersion is not null)
            {
                request.Headers.Add("x-rpc-app_version", appVersion);
            }

            lastRequest = Stopwatch.GetTimestamp();
            using var response = await http.SendAsync(request, token).ConfigureAwait(false);
            var bytes = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(bytes);
            }
            catch (JsonException error)
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw StatusError(response.StatusCode);
                }
                throw new InvalidDataException("米游社调频接口没有返回有效的 JSON。", error);
            }
            try
            {
                var envelope = document.RootElement;
                if (envelope.ValueKind == JsonValueKind.Object && envelope.TryGetProperty("retcode", out var code) &&
                    code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var retcode))
                {
                    if (retcode != 0)
                    {
                        throw new MiYouSheGachaException(retcode, (int)response.StatusCode);
                    }
                    if (response.IsSuccessStatusCode && envelope.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                    {
                        return document;
                    }
                }
                if (!response.IsSuccessStatusCode)
                {
                    throw StatusError(response.StatusCode);
                }
                throw new InvalidDataException("米游社调频接口响应缺少有效数据。");
            }
            catch
            {
                document.Dispose();
                throw;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private Role ReadRole(NoteAccount account)
    {
        if (account.Region != NoteRegion.Mainland || string.IsNullOrEmpty(account.ProtectedCookie))
        {
            throw new ArgumentException("请在「账号管理」绑定国服角色，再选择该角色同步。");
        }
        var (uid, region) = NoteSettingsService.NormalizeRole(account.Uid, account.ServerId);
        return new(uid, region, NoteSettingsService.NormalizeCookie(protector.Unprotect(account.ProtectedCookie)));
    }

    private static GachaPull ReadPull(JsonElement row, GachaPool pool)
    {
        if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty("date", out var date) || date.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("米游社逐抽记录缺少有效的抽取日期。");
        }
        DateTime time;
        try
        {
            time = new DateTime(Part("year"), Part("month"), Part("day"), Part("hour"), Part("minute"), Part("second"));
        }
        catch (ArgumentOutOfRangeException error)
        {
            throw new InvalidDataException("米游社逐抽记录中的抽取日期无效。", error);
        }
        var pull = new GachaPull
        {
            Id = Text(row, "id") ?? "",
            GachaType = pool.Code,
            ItemId = Text(row, "item_id") ?? "",
            Time = time.ToString(GachaJson.TimeFormat, CultureInfo.InvariantCulture),
            Count = "1",
            Name = Text(row, "item_name"),
            ItemType = Text(row, "item_type") switch
            {
                "ITEM_TYPE_AVATAR" => "代理人", "ITEM_TYPE_WEAPON" => "音擎", "ITEM_TYPE_BANGBOO" => "邦布",
                var type => type
            },
            RankType = Text(row, "rarity")?.ToUpperInvariant() switch { "S" => "4", "A" => "3", "B" => "2", _ => null }
        };
        GachaJson.ValidatePull(pull);
        return pull;

        int Part(string name) => NonNegative(date, name) ?? throw new InvalidDataException($"米游社抽取日期缺少 {name}。");
    }

    private static HttpRequestException StatusError(HttpStatusCode status) => new(
        status == HttpStatusCode.TooManyRequests ? "米游社调频接口请求过于频繁，请稍后重试。" : $"米游社调频接口返回 HTTP {(int)status}。",
        null, status);

    private static JsonElement RequireArray(JsonElement parent, string key) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Array ? value :
            throw new InvalidDataException($"米游社调频响应缺少 {key} 列表。");

    private static string? Text(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) &&
        value.ValueKind is JsonValueKind.String or JsonValueKind.Number ? value.ToString() : null;

    private static int? NonNegative(JsonElement parent, string name) =>
        int.TryParse(Text(parent, name), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;

    public void Dispose()
    {
        http.Dispose();
        gate.Dispose();
    }

    private sealed record Role(string Uid, string Region, string Cookie);
    private sealed record HistoricSightings(IReadOnlyList<GachaSighting> Items, bool IsComplete);
    private sealed record OfficialSighting((string ItemId, DateTimeOffset Time, string Order, int Pulls) Key, GachaSighting Sighting);
}

public sealed class MiYouSheGachaException(int retcode, int httpStatus) : Exception(
    $"米游社调频接口返回 retcode {retcode}（HTTP {httpStatus}）。" + (retcode switch
    {
        -100 or -101 or 10001 => "请在「账号管理」重新登录米游社。",
        10041 => CommunityAccess.NewDevice,
        1034 or -3101 => CommunityAccess.Verify,
        _ => "请检查国服角色、Cookie 与接口参数后重试。"
    }))
{
    public int Retcode { get; } = retcode;
    public int HttpStatus { get; } = httpStatus;
}
