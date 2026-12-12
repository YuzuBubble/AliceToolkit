using System.IO;
using System.Security.Cryptography;
using System.Text;
using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Channels;

internal sealed class GameChannelWorkspace
{
    public const string ManifestName = "sdk_pkg_version";
    public const string SdkLibrary = "ZenlessZoneZero_Data/Plugins/x86_64/PCGameSDK.dll";
    private const string SdkDirectory = "ZenlessZoneZero_Data/Plugins/x86_64/BLPlatform64/";

    public GameChannelWorkspace(string executable, string? dataDirectory = null)
    {
        if (!Path.IsPathFullyQualified(executable) ||
            !Path.GetFileName(executable).Equals(LauncherService.GameExecutableName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("请先选择 ZenlessZoneZero.exe 的完整路径。");
        }

        Executable = Path.GetFullPath(executable);
        GameDirectory = Path.GetDirectoryName(Executable)!;
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Executable.ToUpperInvariant())));
        DirectoryPath = Path.Combine(dataDirectory ?? Path.Combine(ToolkitDataPaths.DirectoryPath, "ChannelSwitch"), key);
    }

    public string Executable { get; }
    public string GameDirectory { get; }
    public string DirectoryPath { get; }
    public string Work => Path.Combine(DirectoryPath, "backup");
    public string Journal => Path.Combine(Work, "pending.json");
    public string CompletedJournal => Path.Combine(Work, "last-switch.json");

    public string ConfigPath => InGame(GameChannelConfiguration.FileName);
    public bool IsPending => File.Exists(Journal);

    public FileStream Hold()
    {
        EnsureNoReparsePoints(DirectoryPath);
        Directory.CreateDirectory(DirectoryPath);
        var lockFile = Path.Combine(DirectoryPath, "switch.lock");
        EnsureNoReparsePoints(lockFile);
        try
        {
            return File.Open(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException error)
        {
            throw new IOException("此客户端的渠道操作正在进行，或无法锁定本地备份目录。", error);
        }
    }

    public string InGame(string relative)
    {
        CheckChannelFile(relative);
        return CheckedPath(GameDirectory, relative);
    }

    public string Original(string relative) => CheckedPath(Path.Combine(Work, "original"), relative);
    public string Replacement(string relative) => CheckedPath(Path.Combine(Work, "replacement"), relative);

    public static string NormalizeSdkPath(string path)
    {
        var normalized = path.Replace('\\', '/');
        if (!normalized.Equals(ManifestName, StringComparison.OrdinalIgnoreCase) &&
            !normalized.Equals(SdkLibrary, StringComparison.OrdinalIgnoreCase) &&
            !normalized.StartsWith(SdkDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"官方 SDK 清单包含当前换服功能无法处理的路径：{path}。");
        }
        CheckRelativePath(normalized);
        return normalized;
    }

    public static string CheckedPath(string root, string relative)
    {
        CheckRelativePath(relative);
        var path = Path.GetFullPath(relative.Replace('/', Path.DirectorySeparatorChar), root);
        var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("文件路径超出了客户端目录。");
        }
        EnsureNoReparsePoints(path);
        return path;
    }

    private static void CheckChannelFile(string relative)
    {
        if (!relative.Equals(GameChannelConfiguration.FileName, StringComparison.OrdinalIgnoreCase))
        {
            NormalizeSdkPath(relative);
        }
    }

    private static void CheckRelativePath(string path)
    {
        if (path.Length == 0 || path.Split('/').Any(part => part is "" or "." or ".." ||
            part.EndsWith('.') || part.EndsWith(' ') || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            IsReserved(part)))
        {
            throw new InvalidDataException("渠道文件清单包含无效的 Windows 相对路径。");
        }
    }

    private static bool IsReserved(string part)
    {
        var device = part.Split('.', 2)[0].ToUpperInvariant();
        return device is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$"
            || (device.Length == 4 && device[3] is >= '0' and <= '9' or '¹' or '²' or '³'
                && (device.StartsWith("COM", StringComparison.Ordinal) || device.StartsWith("LPT", StringComparison.Ordinal)));
    }

    public static void EnsureNoReparsePoints(string path)
    {
        for (var candidate = path; !string.IsNullOrEmpty(candidate); candidate = Path.GetDirectoryName(candidate))
        {
            try
            {
                if (File.GetAttributes(candidate).HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new IOException("换服不支持经过符号链接或目录联接的路径。");
                }
            }
            catch (FileNotFoundException)
            {
                // 尚未写入的渠道文件没有文件属性。
            }
            catch (DirectoryNotFoundException)
            {
                // 继续检查其上层目录。
            }
        }
    }

    public void EnsureReadyToLaunch(GameChannel expected)
    {
        if (IsPending)
        {
            throw new InvalidOperationException("存在未完成的渠道切换。请在启动页恢复后再启动游戏。");
        }
        if (expected != GameChannel.Current && GameChannelConfiguration.Read(ConfigPath).Channel != expected)
        {
            throw new InvalidOperationException("客户端当前渠道与所选目标不一致，请重新切换后启动。");
        }
    }
}
