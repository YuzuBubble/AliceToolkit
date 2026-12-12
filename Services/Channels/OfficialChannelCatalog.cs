using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace AliceToolkit.Services.Channels;

internal sealed class OfficialChannelCatalog
{
    private const string ApiBase = "https://hyp-api.mihoyo.com/hyp/hyp-connect/api/";
    private const string OfficialPackageHost = "launcher-webstatic.mihoyo.com";
    private const int MaximumArchiveBytes = 512 * 1024 * 1024;
    private static readonly Publisher Official = new("jGHBHlcOq1", "x6znKlJ0xK", 1, 2);
    private static readonly Publisher Bilibili = new("xV0f4r1GT0", "HXAFlmYa17", 14, 0);
    private static readonly HttpClient DefaultHttp = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 2 * 1024 * 1024
    };

    private readonly HttpClient http;
    public OfficialChannelCatalog() : this(DefaultHttp) { }
    internal OfficialChannelCatalog(HttpClient http) => this.http = http;

    public async Task<ChannelRelease> GetReleaseAsync(string gameVersion, CancellationToken cancellationToken)
    {
        var cnBranch = GetArrayAsync(Official, "getGameBranches", "game_branches", false, cancellationToken);
        var biliBranch = GetArrayAsync(Bilibili, "getGameBranches", "game_branches", false, cancellationToken);
        var cnChecksums = GetArrayAsync(Official, "getGameScanInfo", "game_scan_info", false, cancellationToken);
        var biliChecksums = GetArrayAsync(Bilibili, "getGameScanInfo", "game_scan_info", false, cancellationToken);
        var cnSdk = GetArrayAsync(Official, "getGameChannelSDKs", "game_channel_sdks", true, cancellationToken);
        var biliSdk = GetArrayAsync(Bilibili, "getGameChannelSDKs", "game_channel_sdks", true, cancellationToken);
        await Task.WhenAll(cnBranch, biliBranch, cnChecksums, biliChecksums, cnSdk, biliSdk).ConfigureAwait(false);

        var officialTag = GetTag(cnBranch.Result, Official);
        var bilibiliTag = GetTag(biliBranch.Result, Bilibili);
        if (officialTag != gameVersion || bilibiliTag != gameVersion)
        {
            throw new InvalidOperationException(
                $"本机版本 {gameVersion}，官服 {officialTag}，B 服 {bilibiliTag}。请用原渠道启动器更新到匹配版本后重试。");
        }

        var exeHash = GetExecutableHash(cnChecksums.Result, Official, gameVersion);
        if (!exeHash.Equals(GetExecutableHash(biliChecksums.Result, Bilibili, gameVersion), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("两渠道的本体校验值不同，此版本无法仅替换渠道 SDK。");
        }
        if (cnSdk.Result.GetArrayLength() != 0 || biliSdk.Result.GetArrayLength() != 1)
        {
            throw new InvalidDataException("官方渠道 SDK 清单与支持的官/B 切换格式不符。");
        }
        var item = biliSdk.Result[0];
        var package = item.GetProperty("channel_sdk_pkg");
        var sdkVersion = RequiredString(item, "version");
        if (!MatchesGame(item.GetProperty("game"), Bilibili) || !Version.TryParse(sdkVersion, out _) ||
            RequiredString(item, "pkg_version_file_name") != GameChannelWorkspace.ManifestName ||
            !Uri.TryCreate(RequiredString(package, "url"), UriKind.Absolute, out var url) ||
            !url.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.Ordinal) ||
            !url.Host.Equals(OfficialPackageHost, StringComparison.OrdinalIgnoreCase) ||
            !url.IsDefaultPort || url.UserInfo.Length != 0 ||
            !url.AbsolutePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("无法确认 B 服 SDK 的版本、清单或官方下载地址。");
        }
        if (!long.TryParse(package.GetProperty("size").ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var size) ||
            size <= 0 || size > MaximumArchiveBytes)
        {
            throw new InvalidDataException("官方渠道 SDK 包大小无效。");
        }
        return new ChannelRelease(exeHash, sdkVersion, url, size, ReadMd5(package));
    }

    public async Task DownloadAsync(ChannelRelease release, string destination, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        using var response = await http.GetAsync(release.PackageUri, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is { } contentLength && contentLength != release.PackageSize)
        {
            throw new InvalidDataException("官方渠道 SDK 下载大小与清单不符。");
        }
        await using var input = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
        await using var output = File.Open(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var buffer = new byte[128 * 1024];
        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        long bytes = 0;
        while (await input.ReadAsync(buffer, timeout.Token).ConfigureAwait(false) is var read && read > 0)
        {
            bytes += read;
            if (bytes > release.PackageSize)
            {
                throw new InvalidDataException("官方 SDK 下载超过清单中的大小。");
            }
            md5.AppendData(buffer, 0, read);
            await output.WriteAsync(buffer.AsMemory(0, read), timeout.Token).ConfigureAwait(false);
        }
        if (bytes != release.PackageSize ||
            !Convert.ToHexString(md5.GetHashAndReset()).Equals(release.PackageMd5, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("官方 SDK 包校验失败。");
        }
    }

    private async Task<JsonElement> GetArrayAsync(
        Publisher publisher, string api, string collection, bool includeChannel, CancellationToken token)
    {
        var query = $"?launcher_id={publisher.LauncherId}&language=zh-cn&game_ids%5B%5D={publisher.GameId}";
        if (includeChannel)
        {
            query += $"&channel={publisher.Channel}&sub_channel={publisher.SubChannel}";
        }
        try
        {
            var bytes = await http.GetByteArrayAsync(ApiBase + api + query, token).ConfigureAwait(false);
            using var document = JsonDocument.Parse(bytes);
            var root = document.RootElement;
            var code = root.GetProperty("retcode").GetInt32();
            if (code != 0)
            {
                throw new InvalidOperationException($"官方启动器接口 {api} 返回 {code}：{root.GetProperty("message").GetString()}");
            }
            var result = root.GetProperty("data").GetProperty(collection);
            if (result.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException($"官方接口 {api} 的清单格式有误。");
            }
            return result.Clone();
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException)
        {
            throw new InvalidDataException($"无法读取官方接口 {api} 的响应。", error);
        }
    }

    private static string GetTag(JsonElement branches, Publisher publisher)
    {
        foreach (var branch in branches.EnumerateArray())
        {
            if (MatchesGame(branch.GetProperty("game"), publisher))
            {
                return RequiredString(branch.GetProperty("main"), "tag");
            }
        }
        throw new InvalidDataException("官方启动器未返回目标渠道的正式版本。");
    }

    private static string GetExecutableHash(JsonElement checksums, Publisher publisher, string version)
    {
        foreach (var item in checksums.EnumerateArray())
        {
            if (RequiredString(item, "game_id") == publisher.GameId)
            {
                foreach (var entry in item.GetProperty("game_exe_list").EnumerateArray())
                {
                    if (RequiredString(entry, "version") == version)
                    {
                        return ReadMd5(entry);
                    }
                }
            }
        }
        throw new InvalidDataException("官方启动器未提供匹配版本的主程序校验值。");
    }

    private static bool MatchesGame(JsonElement game, Publisher publisher) =>
        RequiredString(game, "id") == publisher.GameId && RequiredString(game, "biz") == "nap_cn";

    private static string RequiredString(JsonElement value, string key) =>
        value.TryGetProperty(key, out var property) && property.ValueKind == JsonValueKind.String &&
        property.GetString() is { Length: > 0 } text
            ? text
            : throw new InvalidDataException($"官方启动器清单缺少 {key}。");

    private static string ReadMd5(JsonElement value)
    {
        var md5 = RequiredString(value, "md5");
        return md5.Length == 32 && md5.All(Uri.IsHexDigit)
            ? md5
            : throw new InvalidDataException("官方启动器清单的 MD5 无效。");
    }

    private readonly record struct Publisher(string LauncherId, string GameId, int Channel, int SubChannel);
}

internal sealed record ChannelRelease(string ExeMd5, string SdkVersion, Uri PackageUri, long PackageSize, string PackageMd5);
