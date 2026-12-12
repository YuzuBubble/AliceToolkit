using AliceToolkit.Models;

namespace AliceToolkit.Services;

public interface IGameChannelService
{
    GameChannelStatus Inspect(string executable);

    Task<GameChannelStatus> SwitchAsync(
        string executable, GameChannel target, IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    Task<GameChannelStatus> RecoverAsync(string executable);
}
