using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Notes;

public sealed class NoteApiClient : INoteApiClient, IDisposable
{
    private const string MainlandActivity = "https://api-takumi-record.mihoyo.com/event/game_record_zzz/api/zzz/note";
    private const string OverseasActivity = "https://sg-act-public-api.hoyolab.com/event/game_record_zzz/api/zzz/note";
    private const string MainlandApp = "https://api-takumi.mihoyo.com/game_record/app/zzz/api/note";
    private const string OverseasApp = "https://bbs-api-os.hoyolab.com/game_record/app/zzz/api/note";

    private readonly INoteCookieProtector protector;
    private readonly TimeProvider clock;
    private readonly HttpClient client;

    public NoteApiClient(INoteCookieProtector protector, TimeProvider clock)
        : this(protector, clock, new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })
    {
    }

    public NoteApiClient(INoteCookieProtector protector, TimeProvider clock, HttpMessageHandler handler)
    {
        this.protector = protector;
        this.clock = clock;
        client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(25),
            MaxResponseContentBufferSize = 1024 * 1024
        };
    }

    public async Task<NoteApiResult> FetchAsync(NoteAccount account, NoteApiParameters settings, CancellationToken cancellationToken)
    {
        var options = NoteSettingsService.NormalizeParameters(settings);
        if (options.AppVersion.Length == 0 || options.ClientType.Length == 0 ||
            (options.SignatureMode != NoteSignatureMode.None && options.Salt.Length == 0))
        {
            throw new ArgumentException("请先在「高级接口参数」填写并保存 App 版本、Client Type，以及所选签名方式需要的 Salt。");
        }

        if (string.IsNullOrWhiteSpace(account.ProtectedCookie))
        {
            throw new ArgumentException("请先为当前账号保存 Cookie。");
        }

        using var request = BuildRequest(account, options);
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var httpStatus = (int)response.StatusCode;
        await using var content = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = document.RootElement;
            var retcode = ReadInt(root, "retcode");
            var messageValue = Property(root, "message");
            var message = messageValue.ValueKind switch
            {
                JsonValueKind.String => messageValue.GetString(),
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                _ => messageValue.GetRawText()
            };
            var data = Property(root, "data");
            var snapshot = response.IsSuccessStatusCode && retcode == 0 && data.ValueKind == JsonValueKind.Object
                ? ReadSnapshot(data, clock.GetUtcNow())
                : null;
            return new NoteApiResult(httpStatus, retcode, message, snapshot);
        }
        catch (JsonException)
        {
            return new NoteApiResult(httpStatus, null, null, null);
        }
    }

    private HttpRequestMessage BuildRequest(NoteAccount account, NoteApiParameters options)
    {
        var key = NoteSettingsService.NormalizeRole(account.Uid, account.ServerId);
        var endpoint = (account.Region, options.Endpoint) switch
        {
            (NoteRegion.Mainland, NoteEndpoint.Activity) => MainlandActivity,
            (NoteRegion.Overseas, NoteEndpoint.Activity) => OverseasActivity,
            (NoteRegion.Mainland, NoteEndpoint.App) => MainlandApp,
            (NoteRegion.Overseas, NoteEndpoint.App) => OverseasApp,
            _ => throw new ArgumentException("区服或便笺接口选项无效。")
        };
        var cookie = NoteSettingsService.NormalizeCookie(protector.Unprotect(account.ProtectedCookie));
        var query = $"role_id={Uri.EscapeDataString(key.Uid)}&server={Uri.EscapeDataString(key.ServerId)}";
        var request = new HttpRequestMessage(HttpMethod.Get, endpoint + "?" + query);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Referrer = new Uri(account.Region == NoteRegion.Mainland
            ? "https://act.mihoyo.com/" : "https://act.hoyolab.com/");
        request.Headers.Add("x-rpc-app_version", options.AppVersion);
        request.Headers.Add("x-rpc-client_type", options.ClientType);
        request.Headers.TryAddWithoutValidation("Cookie", cookie);
        if (options.SignatureMode != NoteSignatureMode.None)
        {
            request.Headers.Add("DS", NoteDsSignature.Create(options.SignatureMode, options.Salt, query, clock.GetUtcNow()));
        }
        return request;
    }

    private static NoteSnapshot ReadSnapshot(JsonElement data, DateTimeOffset capturedAt)
    {
        var energy = Property(data, "energy");
        var progress = Property(energy, "progress");
        var vitality = Property(data, "vitality");
        var bounty = Property(data, "bounty_commission");
        var video = Property(data, "vhs_sale");

        return new NoteSnapshot(
            capturedAt,
            ReadNonNegative(progress, "current"),
            ReadNonNegative(progress, "max"),
            ReadNonNegative(energy, "restore"),
            ScratchCardLabel(ReadText(data, "card_sign")),
            VideoStoreLabel(ReadText(video, "sale_state")),
            new NoteProgress(ReadNonNegative(vitality, "current"), ReadNonNegative(vitality, "max")),
            new NoteProgress(ReadNonNegative(bounty, "num"), ReadNonNegative(bounty, "total")));
    }

    private static string? ScratchCardLabel(string? state) => state switch
    {
        "CardSignDone" => "已刮",
        "CardSignNo" or "CardSignNotDone" => "未刮",
        null or "" => null,
        _ => $"未知（{state}）"
    };

    private static string? VideoStoreLabel(string? state) => state switch
    {
        "SaleStateNo" => "未开始经营",
        "SaleStateDoing" => "经营中",
        "SaleStateDone" => "经营已结束",
        null or "" => null,
        _ => $"未知（{state}）"
    };

    private static int? ReadNonNegative(JsonElement source, string name) =>
        ReadInt(source, name) is int value && value >= 0 ? value : null;

    private static int? ReadInt(JsonElement source, string name)
    {
        var value = Property(source, name);
        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var number) => number,
            JsonValueKind.String when int.TryParse(value.GetString(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var number) => number,
            _ => null
        };
    }

    private static string? ReadText(JsonElement source, string name) =>
        Property(source, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    private static JsonElement Property(JsonElement source, string name) =>
        source.ValueKind == JsonValueKind.Object && source.TryGetProperty(name, out var value) ? value : default;

    public void Dispose() => client.Dispose();
}
