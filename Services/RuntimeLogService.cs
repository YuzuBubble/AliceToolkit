using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using AliceToolkit.Helpers;

namespace AliceToolkit.Services;

public sealed class RuntimeLogService : IRuntimeLogService
{
    private static readonly object WriteGate = new();
    private readonly string directory;
    private readonly TimeProvider clock;

    public RuntimeLogService(TimeProvider clock) : this(ToolkitDataPaths.LogsPath, clock)
    {
    }

    public RuntimeLogService(string directory, TimeProvider clock)
    {
        this.directory = Path.GetFullPath(directory);
        this.clock = clock;
    }

    public string DirectoryPath => directory;

    public void OpenDirectory()
    {
        Directory.CreateDirectory(directory);
        using var process = Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
    }

    public void Write(string operation, Exception? error = null)
    {
        var now = clock.GetLocalNow();
        var timestamp = now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);
        var date = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var details = error is null ? "" : $" [{error.GetType().Name}, HRESULT 0x{error.HResult:X8}]";
        try
        {
            lock (WriteGate)
            {
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, $"AliceToolkit-{date}.log"),
                    $"{timestamp} {operation}{details}{Environment.NewLine}");
            }
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or SecurityException)
        {
            // 日志失败不阻断应用运行。
        }
    }
}
