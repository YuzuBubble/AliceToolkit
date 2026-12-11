using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AliceToolkit.Models;

namespace AliceToolkit.Helpers;

internal static class GachaJson
{
    public const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

    private static readonly HashSet<string> Languages = new(StringComparer.Ordinal)
    {
        "de-de", "en-us", "es-es", "fr-fr", "id-id", "it-it", "ja-jp", "ko-kr",
        "pt-pt", "ru-ru", "th-th", "tr-tr", "vi-vn", "zh-cn", "zh-tw"
    };

    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };

    public static string NormalizeUid(string? value)
    {
        if (!ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var uid) || uid == 0)
        {
            throw new InvalidDataException("UID 必须是正整数。");
        }
        return uid.ToString(CultureInfo.InvariantCulture);
    }

    public static string? KnownLanguage(string? language) =>
        language is not null && Languages.Contains(language) ? language : null;

    public static void ValidateAccount(GachaAccount? account)
    {
        if (account?.List is null)
        {
            throw new InvalidDataException("缺少调频记录列表 list。");
        }

        NormalizeUid(account.Uid);
        if (account.Timezone is < -12 or > 14)
        {
            throw new InvalidDataException($"UID {account.Uid} 的 timezone 超出有效范围。");
        }

        if (account.Lang is not null && KnownLanguage(account.Lang) is null)
        {
            throw new InvalidDataException($"UID {account.Uid} 的 lang 不是 UIGF 支持的语言代码。");
        }

        foreach (var pull in account.List)
        {
            ValidatePull(pull);
        }
    }

    public static void ValidatePull(GachaPull? pull)
    {
        if (pull is null || pull.Id is not { Length: >= 1 and <= 19 } ||
            !pull.Id.All(char.IsAsciiDigit) || string.IsNullOrWhiteSpace(pull.ItemId))
        {
            throw new InvalidDataException("调频记录缺少有效的 id 或 item_id。");
        }

        if (!GachaPool.All.Any(pool => pool.Code == pull.GachaType))
        {
            throw new InvalidDataException("记录的 gacha_type 不属于 UIGF v4 的绝区零频段 1、2、3、5。");
        }

        if (!DateTime.TryParseExact(pull.Time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            throw new InvalidDataException("调频记录的 time 必须是有效的 yyyy-MM-dd HH:mm:ss 时间。");
        }
    }

    public static ulong NumericId(GachaPull pull) =>
        ulong.Parse(pull.Id, NumberStyles.None, CultureInfo.InvariantCulture);

    public static async Task WriteAtomicAsync<T>(string path, T value, CancellationToken cancellationToken)
    {
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".alice-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 64 * 1024, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, value, Options, cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            DeleteTemporary(temporary);
        }
    }

    public static void DeleteTemporary(string temporary)
    {
        try
        {
            File.Delete(temporary);
        }
        catch (IOException)
        {
            // 清理失败时保留原本的读取或写入结果。
        }
        catch (UnauthorizedAccessException)
        {
            // 清理失败时保留原本的读取或写入结果。
        }
    }
}

public sealed class GachaUidConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.String => GachaJson.NormalizeUid(reader.GetString()),
            JsonTokenType.Number when reader.TryGetUInt64(out var uid) && uid > 0 =>
                uid.ToString(CultureInfo.InvariantCulture),
            _ => throw new JsonException("UIGF UID 必须是正整数字符串或整数。")
        };

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(GachaJson.NormalizeUid(value));
}
