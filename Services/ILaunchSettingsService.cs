using AliceToolkit.Models;

namespace AliceToolkit.Services;

public interface ILaunchSettingsService
{
    Task ExportAsync(string path, CancellationToken cancellationToken = default);
    AppConfig Reset();
}
