using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using AliceToolkit.Helpers;

namespace AliceToolkit.Services.Gacha;

public sealed partial class GachaCacheReader : IGachaCacheReader
{
    private const int MaxLinkLength = 8192;
    private const int ScanOverlap = 2 * MaxLinkLength + 4;

    public Task<string> ReadLatestLinkAsync(string gameExecutable, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            var source = FindLatestCache(gameExecutable, cancellationToken);
            var temporary = Path.Combine(Path.GetTempPath(), $"AliceToolkit-gacha-{Guid.NewGuid():N}.tmp");
            try
            {
                await using var copy = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite,
                    FileShare.ReadWrite | FileShare.Delete, bufferSize: 64 * 1024,
                    FileOptions.Asynchronous | FileOptions.DeleteOnClose);
                await using (var original = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
                    bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    await original.CopyToAsync(copy, cancellationToken).ConfigureAwait(false);
                    await copy.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                await using var readOnlyCopy = new FileStream(temporary, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, bufferSize: 64 * 1024,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                var link = await FindLinkAsync(readOnlyCopy, cancellationToken).ConfigureAwait(false);
                return link?.MakeApiUri().AbsoluteUri ?? throw new InvalidDataException(
                    "最新缓存中未找到调频记录链接。请在游戏内打开一次调频历史页面，再同步或手动粘贴链接。");
            }
            catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33)
            {
                throw new IOException("游戏缓存被独占，无法复制。请关闭游戏后重试，或手动粘贴调频记录链接。", error);
            }
        }, cancellationToken);

    private static string FindLatestCache(string gameExecutable, CancellationToken cancellationToken)
    {
        var gameDirectory = string.IsNullOrWhiteSpace(gameExecutable) ? null : Path.GetDirectoryName(gameExecutable);
        if (string.IsNullOrWhiteSpace(gameDirectory) || !Path.IsPathFullyQualified(gameDirectory))
        {
            throw new InvalidDataException("请先在「启动与补丁」中填写并保存游戏主程序路径。");
        }

        var webCaches = Path.Combine(gameDirectory, "ZenlessZoneZero_Data", "webCaches");
        if (!Directory.Exists(webCaches))
        {
            throw new DirectoryNotFoundException("未找到游戏的 webCaches 目录。请检查安装路径，或手动粘贴调频记录链接。");
        }

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true
        };
        FileInfo? newest = null;
        foreach (var path in Directory.EnumerateFiles(webCaches, "data_2", options))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = new FileInfo(path);
            if (file.Directory?.Name.Equals("Cache_Data", StringComparison.OrdinalIgnoreCase) != true ||
                file.Directory.Parent?.Name.Equals("Cache", StringComparison.OrdinalIgnoreCase) != true || !file.Exists)
            {
                continue;
            }

            if (newest is null || file.LastWriteTimeUtc > newest.LastWriteTimeUtc ||
                (file.LastWriteTimeUtc == newest.LastWriteTimeUtc &&
                    string.CompareOrdinal(file.FullName, newest.FullName) > 0))
            {
                newest = file;
            }
        }
        return newest?.FullName ?? throw new FileNotFoundException(
            "未找到 Cache\\Cache_Data\\data_2。请先打开游戏内调频历史页面，或手动粘贴链接。");
    }

    private static async Task<GachaLogLink?> FindLinkAsync(Stream snapshot, CancellationToken cancellationToken)
    {
        var buffer = new byte[64 * 1024 + ScanOverlap];
        var overlap = 0;
        long offset = 0;
        long latestOffset = -1;
        GachaLogLink? latestLink = null;
        while (true)
        {
            var read = await snapshot.ReadAtLeastAsync(buffer.AsMemory(overlap), buffer.Length - overlap,
                false, cancellationToken).ConfigureAwait(false);
            var length = overlap + read;
            var finished = length < buffer.Length;
            var safeStartLimit = finished ? length : length - ScanOverlap;
            Collect(Encoding.Latin1.GetString(buffer, 0, length), 1, 0);
            for (var alignment = 0; alignment < 2 && alignment < length; alignment++)
            {
                var alignedLength = (length - alignment) & ~1;
                Collect(Encoding.Unicode.GetString(buffer, alignment, alignedLength), 2, alignment);
            }

            if (finished)
            {
                return latestLink;
            }

            Buffer.BlockCopy(buffer, safeStartLimit, buffer, 0, ScanOverlap);
            overlap = ScanOverlap;
            offset += safeStartLimit;

            void Collect(string text, int stride, int alignment)
            {
                foreach (Match match in CacheUrlPattern().Matches(text))
                {
                    var start = match.Index * stride + alignment;
                    if (start >= safeStartLimit || match.Length > MaxLinkLength)
                    {
                        continue;
                    }

                    var link = GachaLogLink.TryParse(match.Value);
                    var absoluteOffset = offset + start;
                    if (link is not null && (latestLink is null || link.Timestamp > latestLink.Timestamp ||
                        (link.Timestamp == latestLink.Timestamp && absoluteOffset > latestOffset)))
                    {
                        latestLink = link;
                        latestOffset = absoluteOffset;
                    }
                }
            }
        }
    }

    [GeneratedRegex("""https://(?:public-operation-nap\.mihoyo\.com|public-operation-nap-sg\.hoyoverse\.com|webstatic\.mihoyo\.com|gs\.hoyoverse\.com|webstatic-sea\.hoyoverse\.com)/[A-Z0-9_~:/?@!$&()*+,;=.%#-]+""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex CacheUrlPattern();
}
