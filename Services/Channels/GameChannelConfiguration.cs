using System.IO;
using System.Text;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Channels;

internal sealed class GameChannelConfiguration
{
    public const string FileName = "config.ini";
    private const string OfficialCps = "zzz_mktbackup2_pc";
    private const string BilibiliCps = "zzz_bilibili_pc";
    private const string SdkVersionKey = "plugin_sdk_version";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly byte[] Bom = Encoding.UTF8.GetPreamble();

    private readonly string[] lines;
    private readonly string lineEnding;
    private readonly bool hasBom;
    private readonly Dictionary<string, int> fields = new(StringComparer.OrdinalIgnoreCase);
    private readonly int sectionEnd;

    private GameChannelConfiguration(byte[] data)
    {
        hasBom = data.AsSpan().StartsWith(Bom);
        var ini = Utf8.GetString(data.AsSpan(hasBom ? Bom.Length : 0));
        lineEnding = ini.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        lines = ini.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var seenGeneral = false;
        var inGeneral = false;
        sectionEnd = lines.Length;

        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                if (inGeneral)
                {
                    sectionEnd = index;
                }
                inGeneral = line[1..^1].Trim().Equals("General", StringComparison.OrdinalIgnoreCase);
                if (inGeneral && seenGeneral)
                {
                    throw new InvalidDataException("客户端配置有重复的 [General] 节，请用原安装渠道的启动器检查文件。");
                }
                seenGeneral |= inGeneral;
                continue;
            }

            var separator = line.IndexOf('=');
            if (!inGeneral || separator <= 0 || line[0] is ';' or '#')
            {
                continue;
            }
            var key = line[..separator].Trim();
            if (IsChannelField(key) && !fields.TryAdd(key, index))
            {
                throw new InvalidDataException($"客户端配置有重复的 {key} 字段，请用原安装渠道的启动器检查文件。");
            }
        }

        if (!System.Version.TryParse(Get("game_version"), out var version) || version.Build < 0)
        {
            throw new InvalidDataException("客户端配置缺少有效的游戏版本。");
        }
        Version = version.ToString();
        SdkVersion = Get(SdkVersionKey) is { Length: > 0 } sdkVersion ? sdkVersion : Get("sdk_version");

        var channel = Get("channel");
        var subChannel = Get("sub_channel");
        var cps = Get("cps").ToLowerInvariant();
        var gameBiz = Get("game_biz").ToLowerInvariant();
        Channel = (channel, subChannel, cps, gameBiz) switch
        {
            (_, _, _, "nap_global") => GameChannel.International,
            ("14", "0", BilibiliCps or "bilibili", "" or "nap_cn" or "nap_bilibili") => GameChannel.Bilibili,
            ("1", "0" or "1" or "2", OfficialCps or "mihoyo" or "hyp_mihoyo" or "pcbackup322" or "zzz_mihoyo_pc",
                "" or "nap_cn") => GameChannel.Official,
            _ => null
        };
    }

    public GameChannel? Channel { get; }
    public string Version { get; }
    public string SdkVersion { get; }

    public static GameChannelConfiguration Read(string path) => Parse(ReadBytes(path));
    public static GameChannelConfiguration Parse(byte[] data) => new(data);

    public static byte[] ReadBytes(string path)
    {
        using var input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (input.Length > 64 * 1024)
        {
            throw new InvalidDataException("客户端配置超过 64 KB，无法校验其渠道。");
        }
        var bytes = new byte[(int)input.Length];
        input.ReadExactly(bytes);
        return bytes;
    }

    public byte[] Render(GameChannel target, string bilibiliSdkVersion)
    {
        var values = target switch
        {
            GameChannel.Official => new[] { ("channel", "1"), ("sub_channel", "2"), ("cps", OfficialCps), (SdkVersionKey, "") },
            GameChannel.Bilibili => new[] { ("channel", "14"), ("sub_channel", "0"), ("cps", BilibiliCps), (SdkVersionKey, bilibiliSdkVersion) },
            _ => throw new ArgumentOutOfRangeException(nameof(target))
        };
        var output = lines.ToList();
        if (fields.TryGetValue("game_biz", out var bizIndex) && Get("game_biz").Equals("nap_bilibili", StringComparison.OrdinalIgnoreCase))
        {
            output[bizIndex] = output[bizIndex][..(output[bizIndex].IndexOf('=') + 1)] + "nap_cn";
        }
        var insertion = sectionEnd;
        if (insertion == lines.Length && lines[^1].Length == 0)
        {
            insertion--;
        }
        if (fields.TryGetValue("sdk_version", out var legacySdkIndex))
        {
            var line = output[legacySdkIndex];
            output[legacySdkIndex] = line[..(line.IndexOf('=') + 1)] +
                (target == GameChannel.Bilibili ? bilibiliSdkVersion : "");
        }
        foreach (var (key, value) in values)
        {
            if (fields.TryGetValue(key, out var index))
            {
                var prefixLength = output[index].IndexOf('=') + 1;
                output[index] = output[index][..prefixLength] + value;
            }
            else if (value.Length != 0)
            {
                output.Insert(insertion++, $"{key}={value}");
            }
        }

        var bytes = Utf8.GetBytes(string.Join(lineEnding, output));
        return hasBom ? [.. Bom, .. bytes] : bytes;
    }

    private string Get(string key) => fields.TryGetValue(key, out var index)
        ? lines[index][(lines[index].IndexOf('=') + 1)..].Trim()
        : "";

    private static bool IsChannelField(string key) =>
        key.Equals("channel", StringComparison.OrdinalIgnoreCase)
        || key.Equals("sub_channel", StringComparison.OrdinalIgnoreCase)
        || key.Equals("cps", StringComparison.OrdinalIgnoreCase)
        || key.Equals("game_biz", StringComparison.OrdinalIgnoreCase)
        || key.Equals("game_version", StringComparison.OrdinalIgnoreCase)
        || key.Equals("sdk_version", StringComparison.OrdinalIgnoreCase)
        || key.Equals(SdkVersionKey, StringComparison.OrdinalIgnoreCase);
}
