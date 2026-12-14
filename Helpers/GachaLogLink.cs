using System.Globalization;
using System.IO;

namespace AliceToolkit.Helpers;

internal sealed class GachaLogLink
{
    private const string ApiPath = "/common/gacha_record/api/getGachaLog";
    private const string ChinaApi = "public-operation-nap.mihoyo.com";
    private const string OverseasApi = "public-operation-nap-sg.hoyoverse.com";

    private readonly string host;
    private readonly Dictionary<string, string> parameters;

    private GachaLogLink(string host, Dictionary<string, string> parameters)
    {
        this.host = host;
        this.parameters = parameters;
    }

    public string? Region => parameters.GetValueOrDefault("region");
    public string? Language => parameters.GetValueOrDefault("lang");
    public long Timestamp
    {
        get
        {
            if (!long.TryParse(parameters.GetValueOrDefault("timestamp"), NumberStyles.None,
                    CultureInfo.InvariantCulture, out var value)) return 0;
            if (value >= 1_000_000_000_000) value /= 1000;
            return value is > 0 and <= 253402300799 ? value : 0;
        }
    }

    public string TimeHint => Timestamp == 0 ? "" :
        $"链接时间 {DateTimeOffset.FromUnixTimeSeconds(Timestamp).ToLocalTime():yyyy-MM-dd HH:mm}。";

    public static GachaLogLink Parse(string url) => TryParse(url)
        ?? throw new InvalidDataException("请粘贴含 authkey 的《绝区零》调频记录 HTTPS 链接。");

    public static GachaLogLink? TryParse(string text)
    {
        if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !uri.IsDefaultPort || uri.UserInfo.Length != 0)
        {
            return null;
        }

        var host = ResolveHost(uri);
        if (host is null)
        {
            return null;
        }

        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        var fragmentQuery = uri.Fragment.IndexOf('?');
        if (!AddParameters(uri.Query.TrimStart('?'), parameters) ||
            (fragmentQuery >= 0 && !AddParameters(uri.Fragment[(fragmentQuery + 1)..], parameters)) ||
            !parameters.TryGetValue("authkey", out var key) || string.IsNullOrWhiteSpace(key) ||
            key.Any(char.IsWhiteSpace) || key.Any(char.IsControl))
        {
            return null;
        }

        foreach (var pageArgument in new[] { "real_gacha_type", "page", "size", "end_id" })
        {
            parameters.Remove(pageArgument);
        }
        return new GachaLogLink(host, parameters);
    }

    public Uri MakeApiUri() => BuildUri(parameters);

    public Uri MakePageUri(string pool, int page, string endId)
    {
        var query = new Dictionary<string, string>(parameters, StringComparer.Ordinal)
        {
            ["real_gacha_type"] = pool,
            ["page"] = page.ToString(CultureInfo.InvariantCulture),
            ["size"] = "20",
            ["end_id"] = endId
        };
        return BuildUri(query);
    }

    private Uri BuildUri(Dictionary<string, string> query) => new UriBuilder("https", host)
    {
        Path = ApiPath,
        Query = string.Join('&', query.Select(entry =>
            $"{Uri.EscapeDataString(entry.Key)}={Uri.EscapeDataString(entry.Value)}"))
    }.Uri;

    private static string? ResolveHost(Uri uri)
    {
        if (uri.AbsolutePath == ApiPath && uri.IdnHost is ChinaApi or OverseasApi)
        {
            return uri.IdnHost;
        }

        if (!uri.AbsolutePath.StartsWith("/nap/event/", StringComparison.Ordinal) ||
            !uri.AbsolutePath.Contains("gacha", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return uri.IdnHost switch
        {
            "webstatic.mihoyo.com" => ChinaApi,
            "gs.hoyoverse.com" or "webstatic-sea.hoyoverse.com" => OverseasApi,
            _ => null
        };
    }

    private static bool AddParameters(string query, Dictionary<string, string> parameters)
    {
        foreach (var entry in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = entry.IndexOf('=');
            if (separator < 1)
            {
                continue;
            }

            var name = Uri.UnescapeDataString(entry[..separator]);
            var value = Uri.UnescapeDataString(entry[(separator + 1)..]);
            if (name == "authkey" && parameters.TryGetValue(name, out var previous) && previous != value)
            {
                return false;
            }

            parameters[name] = value;
        }
        return true;
    }
}
