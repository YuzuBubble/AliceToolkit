using AliceToolkit.Helpers;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using AliceToolkit.Models;
using AliceToolkit.Services.Notes;

namespace AliceToolkit.Services.Accounts;

public interface ICommunityRoleClient
{
    Task<IReadOnlyList<CommunityRole>> ReadRolesAsync(NoteRegion region, string cookie, CancellationToken cancellationToken);
}

public sealed class CommunityRoleClient : ICommunityRoleClient, IDisposable
{
    private readonly HttpClient http;

    public CommunityRoleClient() : this(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
    }

    public CommunityRoleClient(HttpMessageHandler handler)
    {
        http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(20),
            MaxResponseContentBufferSize = 512 * 1024
        };
    }

    public async Task<IReadOnlyList<CommunityRole>> ReadRolesAsync(
        NoteRegion region, string cookie, CancellationToken cancellationToken)
    {
        var site = CommunityLoginSite.For(region);
        var normalized = NoteSettingsService.NormalizeCookie(cookie);
        using var request = new HttpRequestMessage(HttpMethod.Get, site.Roles);
        request.Headers.Referrer = site.Referrer;
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Add("Cookie", normalized);

        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType != "application/json")
        {
            throw new CommunityRoleRequestException(response.StatusCode, null);
        }

        using var body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = document.RootElement;
        int? retcode = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("retcode", out var code) &&
            code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var number) ? number : null;
        if (!response.IsSuccessStatusCode || retcode is not null and not 0)
        {
            throw new CommunityRoleRequestException(response.StatusCode, retcode);
        }
        if (retcode != 0 || !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("list", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("官方角色接口缺少可读取的角色列表。");
        }

        var gameBiz = region == NoteRegion.Mainland ? "nap_cn" : "nap_global";
        var roles = new List<CommunityRole>();
        foreach (var row in list.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Text(row, "game_biz") is { Length: > 0 } upstreamBiz && upstreamBiz != gameBiz)
            {
                continue;
            }
            var (uid, server) = NoteSettingsService.NormalizeRole(Text(row, "game_uid"), Text(row, "region"));
            roles.Add(new(uid, server, Text(row, "region_name") ?? server, Text(row, "nickname") ?? ""));
        }
        return roles.DistinctBy(role => (role.Uid, role.ServerId)).ToArray();
    }

    private static string? Text(JsonElement row, string name) => row.ValueKind == JsonValueKind.Object &&
        row.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.Number
        ? value.ToString()
        : null;

    public void Dispose() => http.Dispose();
}

public sealed class CommunityRoleRequestException(HttpStatusCode status, int? retcode) : Exception(
    $"角色接口返回 HTTP {(int)status}" + (retcode is { } code ? $"，retcode {code}。" : "。") +
    (retcode switch
    {
        10041 => CommunityAccess.NewDevice,
        1034 or -3101 => CommunityAccess.Verify,
        -345 => "读取角色被拒绝，请核对登录状态并留意官方页面的验证提示。",
        -100 or -101 or 10001 => "请先在上方官方页面完成登录，再读取角色。",
        _ when status == HttpStatusCode.TooManyRequests => "请求过于频繁，请稍后手动重试。",
        _ => "请检查登录状态、区服与网络后重试。"
    }))
{
    public int? Retcode { get; } = retcode;
    public HttpStatusCode HttpStatus { get; } = status;
}
