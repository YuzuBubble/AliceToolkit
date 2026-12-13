using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Channels;

internal sealed class GameChannelService : IGameChannelService
{
    private readonly OfficialChannelCatalog catalog;
    private readonly IRuntimeLogService log;
    private readonly string dataDirectory;

    public GameChannelService(OfficialChannelCatalog catalog, IRuntimeLogService log)
        : this(catalog, log, Path.Combine(ToolkitDataPaths.DirectoryPath, "ChannelSwitch")) { }

    internal GameChannelService(OfficialChannelCatalog catalog, IRuntimeLogService log, string dataDirectory)
    {
        this.catalog = catalog;
        this.log = log;
        this.dataDirectory = Path.GetFullPath(dataDirectory);
    }

    public GameChannelStatus Inspect(string executable)
    {
        if (string.IsNullOrWhiteSpace(executable))
        {
            return new(null, null, false, "选择游戏主程序后可识别客户端渠道。");
        }
        var pending = false;
        try
        {
            var workspace = Open(executable);
            pending = workspace.IsPending;
            var config = GameChannelConfiguration.Read(workspace.ConfigPath);
            if (!pending && config.Channel is { } channel && channel != GameChannel.International)
            {
                EnsureChannelFilesPresent(workspace, channel);
            }
            var detail = pending ? "发现未完成的换服，请先恢复。" :
                config.Channel is { } current ? $"当前客户端：{GameChannelStatus.DisplayName(current)} · {config.Version}" :
                $"版本 {config.Version} 的客户端渠道无法识别，请核对官方安装目录和 game_biz。";
            return new(config.Channel, config.Version, pending, detail);
        }
        catch (Exception error) when (IsExpected(error))
        {
            return new(null, null, pending, pending ? "发现未完成的换服，请先恢复。" : $"无法识别客户端渠道。{error.Message}");
        }
    }

    public Task<GameChannelStatus> SwitchAsync(
        string executable, GameChannel target, IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        Task.Run(() => SwitchCoreAsync(executable, target, progress, cancellationToken), cancellationToken);

    public Task<GameChannelStatus> RecoverAsync(string executable) => Task.Run(() =>
    {
        var workspace = Open(executable);
        using var lease = workspace.Hold();
        if (workspace.IsPending)
        {
            Recover(workspace, ReadJournal(workspace));
        }
        return Inspect(executable);
    });

    private async Task<GameChannelStatus> SwitchCoreAsync(
        string executable, GameChannel target, IProgress<string>? progress, CancellationToken token)
    {
        if (target is not (GameChannel.Official or GameChannel.Bilibili))
        {
            throw new ArgumentException("请选择国服官服或 B 服作为目标。", nameof(target));
        }
        var workspace = Open(executable);
        using var lease = workspace.Hold();
        if (workspace.IsPending)
        {
            throw new InvalidOperationException("存在未完成的切换。请先恢复，再切换渠道。");
        }
        var configBytes = GameChannelConfiguration.ReadBytes(workspace.ConfigPath);
        var config = GameChannelConfiguration.Parse(configBytes);
        if (config.Channel is not { } initial || initial == GameChannel.International)
        {
            throw new InvalidDataException("当前安装不是可识别的国服官服或 B 服。");
        }
        EnsureChannelFilesPresent(workspace, initial);
        if (initial == target)
        {
            return Inspect(executable);
        }
        EnsureGameClosed(workspace);
        progress?.Report("正在核对官方渠道、当前版本和主程序校验值…");
        var release = await catalog.GetReleaseAsync(config.Version, token).ConfigureAwait(false);
        if (FileHash(workspace.Executable, HashAlgorithmName.MD5) != release.ExeMd5.ToUpperInvariant())
        {
            throw new InvalidDataException("本机游戏主程序与官方校验值不一致，请用原安装渠道的启动器修复游戏。");
        }
        if (initial == GameChannel.Bilibili && config.SdkVersion.Length != 0 && config.SdkVersion != release.SdkVersion)
        {
            throw new InvalidDataException($"本机 B 服 SDK 为 {config.SdkVersion}，官方发布为 {release.SdkVersion}。请先更新 B 服。");
        }

        progress?.Report("正在准备并校验官方 B 服 SDK…");
        using var bundle = await OpenArchiveAsync(workspace, release, token).ConfigureAwait(false);
        EnsureGameClosed(workspace);
        ResetWorkspace(workspace);
        progress?.Report("正在备份当前渠道文件…");
        var changes = new List<ChannelFileChange>();
        foreach (var entry in bundle.Entries)
        {
            token.ThrowIfCancellationRequested();
            var path = workspace.InGame(entry.Path);
            if (initial == GameChannel.Bilibili)
            {
                var backup = workspace.Original(entry.Path);
                CopyFile(path, backup);
                ChannelSdkArchive.VerifyInstalled(backup, entry);
                changes.Add(new(entry.Path, FileHash(backup), null));
            }
            else
            {
                if (File.Exists(path) || Directory.Exists(path))
                {
                    throw new InvalidDataException($"官服目录仍有渠道文件 {entry.Path}，请检查当前安装。");
                }
                var replacement = workspace.Replacement(entry.Path);
                bundle.Extract(entry, replacement);
                changes.Add(new(entry.Path, null, FileHash(replacement)));
            }
        }

        var initialConfig = workspace.Original(GameChannelConfiguration.FileName);
        var targetConfig = workspace.Replacement(GameChannelConfiguration.FileName);
        WriteFile(initialConfig, configBytes);
        WriteFile(targetConfig, config.Render(target, release.SdkVersion));
        changes.Add(new(GameChannelConfiguration.FileName, FileHash(initialConfig), FileHash(targetConfig)));
        var journal = new ChannelJournal(1, workspace.Executable, release.ExeMd5, changes.ToArray());

        token.ThrowIfCancellationRequested();
        EnsureGameClosed(workspace);
        EnsureFileStates(workspace, journal, requireOriginal: true);
        EnsureGameClosed(workspace);
        WriteJournal(workspace, journal);
        try
        {
            progress?.Report("正在应用目标渠道，完成前请保持游戏关闭…");
            foreach (var change in journal.Changes)
            {
                token.ThrowIfCancellationRequested();
                if (change.Path == GameChannelConfiguration.FileName)
                {
                    EnsureGameClosed(workspace);
                }
                ApplyFile(workspace, change, restore: false);
            }
            if (GameChannelConfiguration.Read(workspace.ConfigPath).Channel != target)
            {
                throw new InvalidDataException("写入后的渠道与目标不符。");
            }
            File.Move(workspace.Journal, workspace.CompletedJournal);
        }
        catch (Exception error) when (IsExpected(error))
        {
            try
            {
                Recover(workspace, journal);
            }
            catch (Exception recoveryError) when (IsExpected(recoveryError))
            {
                log.Write("渠道切换自动恢复失败", recoveryError);
                throw new IOException($"切换失败，备份已保留。请在启动页执行恢复。{recoveryError.Message}",
                    new AggregateException(error, recoveryError));
            }
            log.Write("渠道切换失败，已恢复原渠道", error);
            throw new IOException($"切换失败，已恢复原渠道。{error.Message}", error);
        }

        log.Write($"切换客户端渠道：{GameChannelStatus.DisplayName(initial)} → {GameChannelStatus.DisplayName(target)}");
        return Inspect(executable);
    }

    private async Task<ChannelSdkArchive> OpenArchiveAsync(GameChannelWorkspace workspace, ChannelRelease release, CancellationToken token)
    {
        var cache = Path.Combine(dataDirectory, "downloads");
        GameChannelWorkspace.EnsureNoReparsePoints(cache);
        Directory.CreateDirectory(cache);
        var path = GameChannelWorkspace.CheckedPath(cache, $"{release.PackageMd5.ToUpperInvariant()}.zip");
        if (File.Exists(path))
        {
            try
            {
                return new(File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read), release);
            }
            catch (InvalidDataException)
            {
                // 用同一份官方元数据重新下载损坏的缓存。
            }
        }
        var temporary = Path.Combine(workspace.DirectoryPath, $"{Guid.NewGuid():N}.download");
        try
        {
            await catalog.DownloadAsync(release, temporary, token).ConfigureAwait(false);
            File.Move(temporary, path, overwrite: true);
            return new(File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read), release);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private void Recover(GameChannelWorkspace workspace, ChannelJournal journal)
    {
        EnsureGameClosed(workspace);
        if (FileHash(workspace.Executable, HashAlgorithmName.MD5) != journal.ExeMd5.ToUpperInvariant())
        {
            throw new InvalidDataException("游戏主程序与备份记录不符，请先检查是否已更新客户端。");
        }
        EnsureFileStates(workspace, journal, requireOriginal: false);
        foreach (var change in journal.Changes)
        {
            ApplyFile(workspace, change, restore: true);
        }
        File.Move(workspace.Journal, workspace.CompletedJournal);
        log.Write("恢复未完成的客户端渠道切换");
    }

    private static void EnsureFileStates(GameChannelWorkspace workspace, ChannelJournal journal, bool requireOriginal)
    {
        foreach (var change in journal.Changes)
        {
            var current = CurrentHash(workspace.InGame(change.Path));
            if (current != change.OriginalHash && (requireOriginal || current != change.TargetHash))
            {
                throw new IOException($"渠道文件 {change.Path} 已被其他程序更改。备份已保留。");
            }
            if (change.OriginalHash is not null && FileHash(workspace.Original(change.Path)) != change.OriginalHash)
            {
                throw new InvalidDataException($"渠道文件 {change.Path} 的备份未通过校验。");
            }
        }
    }

    private static void ApplyFile(GameChannelWorkspace workspace, ChannelFileChange change, bool restore)
    {
        var path = workspace.InGame(change.Path);
        var expected = restore ? change.OriginalHash : change.TargetHash;
        var prior = restore ? change.TargetHash : change.OriginalHash;
        var current = CurrentHash(path);
        if (current == expected)
        {
            return;
        }
        if (current != prior)
        {
            throw new IOException($"渠道文件 {change.Path} 已被其他程序更改。");
        }
        if (expected is null)
        {
            File.Delete(path);
            return;
        }
        var source = restore ? workspace.Original(change.Path) : workspace.Replacement(change.Path);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".alice-channel-{Guid.NewGuid():N}.tmp");
        try
        {
            CopyFile(source, temporary);
            if (FileHash(temporary) != expected)
            {
                throw new InvalidDataException($"渠道文件 {change.Path} 在写入前未通过校验。");
            }
            File.Move(temporary, path, overwrite: prior is not null);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private GameChannelWorkspace Open(string executable)
    {
        var workspace = new GameChannelWorkspace(executable.Trim(), dataDirectory);
        GameChannelWorkspace.EnsureNoReparsePoints(workspace.Executable);
        if (!File.Exists(workspace.Executable))
        {
            throw new FileNotFoundException("找不到所选游戏主程序。", workspace.Executable);
        }
        return workspace;
    }

    private static void EnsureGameClosed(GameChannelWorkspace workspace)
    {
        if (LauncherService.IsNativeGameRunning() || LauncherIsRunning(workspace.GameDirectory))
        {
            throw new InvalidOperationException("请退出《绝区零》和对应的游戏启动器，再操作渠道文件。");
        }
    }

    private static void EnsureChannelFilesPresent(GameChannelWorkspace workspace, GameChannel channel)
    {
        var hasLibrary = File.Exists(workspace.InGame(GameChannelWorkspace.SdkLibrary));
        var hasManifest = File.Exists(workspace.InGame(GameChannelWorkspace.ManifestName));
        var expectsSdk = channel == GameChannel.Bilibili;
        if (hasLibrary != expectsSdk || hasManifest != expectsSdk)
        {
            throw new InvalidDataException("渠道配置与本机的 SDK 文件不一致，请先用原安装渠道的启动器检查游戏。");
        }
    }

    private static bool LauncherIsRunning(string gameDirectory)
    {
        var parent = Directory.GetParent(gameDirectory);
        var root = parent?.Name.Equals("games", StringComparison.OrdinalIgnoreCase) == true ? parent.Parent : parent;
        foreach (var processName in new[] { "HYP", "HoYoPlay", "launcher" })
        {
            var processes = Process.GetProcessesByName(processName);
            try
            {
                foreach (var process in processes)
                {
                    if (process.HasExited)
                    {
                        continue;
                    }
                    if (processName != "launcher")
                    {
                        return true;
                    }
                    try
                    {
                        if (root?.Parent is not null && process.MainModule?.FileName is { } path &&
                            path.StartsWith(root.FullName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                    catch (Win32Exception)
                    {
                        // 其他程序也可能使用 launcher.exe，只有可确认路径时才阻止。
                    }
                }
            }
            finally
            {
                foreach (var process in processes) process.Dispose();
            }
        }
        return false;
    }

    private static void ResetWorkspace(GameChannelWorkspace workspace)
    {
        var work = GameChannelWorkspace.CheckedPath(workspace.DirectoryPath, "backup");
        if (Directory.Exists(work))
        {
            Directory.Delete(work, recursive: true);
        }
        Directory.CreateDirectory(work);
    }

    private static void WriteJournal(GameChannelWorkspace workspace, ChannelJournal journal)
    {
        var temporary = Path.Combine(workspace.Work, "journal.tmp");
        WriteFile(temporary, JsonSerializer.SerializeToUtf8Bytes(journal));
        File.Move(temporary, workspace.Journal);
    }

    private static ChannelJournal ReadJournal(GameChannelWorkspace workspace)
    {
        GameChannelWorkspace.EnsureNoReparsePoints(workspace.Journal);
        using var stream = File.OpenRead(workspace.Journal);
        if (stream.Length > 512 * 1024)
        {
            throw new InvalidDataException("本地换服备份记录过大。");
        }
        var journal = JsonSerializer.Deserialize<ChannelJournal>(stream);
        if (journal is not { Format: 1, Changes.Length: > 0 and <= 1025, ExeMd5.Length: 32 } ||
            !journal.ExeMd5.All(Uri.IsHexDigit) || !workspace.Executable.Equals(journal.Executable, StringComparison.OrdinalIgnoreCase)
            || journal.Changes.Any(change => change?.Path is not { Length: > 0 } ||
                !IsSha256OrMissing(change.OriginalHash) || !IsSha256OrMissing(change.TargetHash) ||
                change.OriginalHash == change.TargetHash)
            || !journal.Changes[^1].Path.Equals(GameChannelConfiguration.FileName, StringComparison.OrdinalIgnoreCase)
            || journal.Changes.Select(change => change.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != journal.Changes.Length)
        {
            throw new InvalidDataException("本地换服备份记录不完整，无法自动恢复。");
        }
        return journal;
    }

    private static bool IsSha256OrMissing(string? hash) => hash is null || hash.Length == 64 && hash.All(Uri.IsHexDigit);
    private static string? CurrentHash(string path) => Directory.Exists(path)
        ? throw new IOException("渠道文件位置被同名目录占用。")
        : File.Exists(path) ? FileHash(path) : null;

    private static string FileHash(string path, HashAlgorithmName? algorithm = null)
    {
        using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ChannelSdkArchive.Hash(stream, algorithm ?? HashAlgorithmName.SHA256);
    }

    private static void CopyFile(string source, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using var input = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var output = File.Open(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        input.CopyTo(output);
        output.Flush(flushToDisk: true);
    }

    private static void WriteFile(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var output = File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        output.Write(bytes);
        output.Flush(flushToDisk: true);
    }

    private static bool IsExpected(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException
        or InvalidOperationException or ArgumentException or Win32Exception or JsonException
        or HttpRequestException or SecurityException or OperationCanceledException;

    private sealed record ChannelJournal(int Format, string Executable, string ExeMd5, ChannelFileChange[] Changes);
    private sealed record ChannelFileChange(string Path, string? OriginalHash, string? TargetHash);
}
