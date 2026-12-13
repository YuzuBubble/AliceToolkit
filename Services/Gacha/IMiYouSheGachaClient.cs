using AliceToolkit.Models;

namespace AliceToolkit.Services.Gacha;

public interface IMiYouSheGachaClient
{
    Task<GachaAccount> ReadPullsAsync(NoteAccount account, string? appVersion, IProgress<GachaProgress>? progress, CancellationToken cancellationToken);
    Task<MiYouSheTuningStats> ReadTuningStatsAsync(NoteAccount account, IProgress<string>? progress, CancellationToken cancellationToken);
}
