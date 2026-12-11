using System.Diagnostics;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

public interface ILauncherService
{
    LaunchPaths DetectPaths(LaunchPaths current);
    LaunchCommand BuildCommand(AppConfig config);
    string FormatCommand(LaunchCommand command);
    Process Start(LaunchCommand command);
    bool IsGameRunning();
}
