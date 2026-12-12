using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace AliceToolkit.Services.Channels;

internal sealed class ChannelSdkArchive : IDisposable
{
    private const int MaximumFiles = 1024;
    private const long MaximumPayloadBytes = 512L * 1024 * 1024;
    private static readonly JsonSerializerOptions ManifestOptions = new(JsonSerializerDefaults.Web);
    private readonly ZipArchive archive;
    private readonly Dictionary<string, ZipArchiveEntry> archiveFiles = new(StringComparer.OrdinalIgnoreCase);

    public ChannelSdkArchive(FileStream package, ChannelRelease release)
    {
        try
        {
            if (package.Length != release.PackageSize ||
                !Hash(package, HashAlgorithmName.MD5).Equals(release.PackageMd5, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("渠道 SDK 包校验失败。");
            }
            package.Position = 0;
            archive = new ZipArchive(package, ZipArchiveMode.Read);
        }
        catch
        {
            package.Dispose();
            throw;
        }
        try
        {
            Entries = ReadManifest();
        }
        catch
        {
            archive.Dispose();
            throw;
        }
    }

    public IReadOnlyList<ChannelSdkFile> Entries { get; }

    public void Extract(ChannelSdkFile entry, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using (var source = archiveFiles[entry.Path].Open())
        using (var output = File.Open(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            CopyExact(source, output, entry.Size);
        }
        VerifyInstalled(target, entry);
    }

    public static void VerifyInstalled(string path, ChannelSdkFile entry)
    {
        using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length != entry.Size || !Hash(file, HashAlgorithmName.MD5).Equals(entry.Md5, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"SDK 文件 {entry.Path} 与官方清单不符。请先用原安装渠道的启动器修复游戏。");
        }
    }

    public static string Hash(Stream stream, HashAlgorithmName algorithm)
    {
        using var hash = IncrementalHash.CreateHash(algorithm);
        var buffer = new byte[128 * 1024];
        int read;
        while ((read = stream.Read(buffer)) > 0)
        {
            hash.AppendData(buffer, 0, read);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private ChannelSdkFile[] ReadManifest()
    {
        if (archive.Entries.Count > MaximumFiles)
        {
            throw new InvalidDataException("官方 SDK 包的文件数超过限制。");
        }
        long bytes = 0;
        foreach (var entry in archive.Entries)
        {
            if (entry.Name.Length == 0 && entry.Length == 0)
            {
                continue;
            }
            var path = GameChannelWorkspace.NormalizeSdkPath(entry.FullName);
            bytes = checked(bytes + entry.Length);
            if (bytes > MaximumPayloadBytes || !archiveFiles.TryAdd(path, entry))
            {
                throw new InvalidDataException("官方 SDK 包中存在过大的内容或重复文件。");
            }
        }
        if (!archiveFiles.TryGetValue(GameChannelWorkspace.ManifestName, out var manifest) ||
            manifest.Length is <= 0 or > 256 * 1024)
        {
            throw new InvalidDataException("官方 SDK 包缺少有效的文件清单。");
        }

        using var source = manifest.Open();
        using var content = new MemoryStream();
        CopyExact(source, content, manifest.Length);
        content.Position = 0;
        var manifestMd5 = Hash(content, HashAlgorithmName.MD5);
        content.Position = 0;
        using var reader = new StreamReader(content);
        var files = new List<ChannelSdkFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }
            var item = JsonSerializer.Deserialize<SdkManifestEntry>(line, ManifestOptions)
                ?? throw new InvalidDataException("SDK 文件清单有空条目。");
            var relative = GameChannelWorkspace.NormalizeSdkPath(item.RemoteName ?? "");
            if (relative.Equals(GameChannelWorkspace.ManifestName, StringComparison.OrdinalIgnoreCase) ||
                !seen.Add(relative) || !archiveFiles.TryGetValue(relative, out var entry) ||
                entry.Length != item.FileSize || item.Md5 is not { Length: 32 } md5 || !md5.All(Uri.IsHexDigit))
            {
                throw new InvalidDataException("SDK 包内容与官方文件清单不一致。");
            }
            files.Add(new ChannelSdkFile(relative, entry.Length, md5));
        }
        if (files.Count + 1 != archiveFiles.Count || !seen.Contains(GameChannelWorkspace.SdkLibrary))
        {
            throw new InvalidDataException("SDK 包缺少登录组件，或包含清单之外的文件。");
        }
        files.Add(new ChannelSdkFile(GameChannelWorkspace.ManifestName, manifest.Length, manifestMd5));
        return files.ToArray();
    }

    private static void CopyExact(Stream source, Stream destination, long length)
    {
        var buffer = new byte[64 * 1024];
        var remaining = length;
        while (remaining > 0)
        {
            var count = (int)Math.Min(buffer.Length, remaining);
            source.ReadExactly(buffer.AsSpan(0, count));
            destination.Write(buffer, 0, count);
            remaining -= count;
        }
        if (source.ReadByte() >= 0)
        {
            throw new InvalidDataException("SDK 文件解压大小与清单不符。");
        }
    }

    public void Dispose() => archive.Dispose();

    private sealed record SdkManifestEntry(string? RemoteName, long FileSize, string? Md5);
}

internal sealed record ChannelSdkFile(string Path, long Size, string Md5);
