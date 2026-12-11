using AliceToolkit.Models;

namespace AliceToolkit.Services.Gacha;

public interface IGachaCacheReader
{
    Task<string> ReadLatestLinkAsync(string gameExecutable, CancellationToken cancellationToken);
}

public interface IGachaApiClient
{
    Task<GachaAccount?> FetchAsync(string url, IProgress<GachaProgress>? progress, CancellationToken cancellationToken);
}

public interface IGachaHistoryStore
{
    IReadOnlyList<string> ListUids();
    Task<GachaAccount?> LoadAsync(string uid, CancellationToken cancellationToken = default);
    Task<GachaMergeResult> MergeAsync(IEnumerable<GachaAccount> accounts, CancellationToken cancellationToken = default);
}

public interface IUigfService
{
    Task<IReadOnlyList<GachaAccount>> ReadAsync(string path, CancellationToken cancellationToken = default);
    Task WriteAsync(string path, IReadOnlyList<GachaAccount> accounts, CancellationToken cancellationToken = default);
}
