using System.Text.Json.Serialization;
using AliceToolkit.Helpers;

namespace AliceToolkit.Models;

public sealed record GachaPull
{
    public required string Id { get; init; }
    public required string GachaType { get; init; }
    public required string ItemId { get; init; }
    public required string Time { get; init; }
    public string? GachaId { get; init; }
    public string? Count { get; init; }
    public string? Name { get; init; }
    public string? ItemType { get; init; }
    public string? RankType { get; init; }

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? $"物品 {ItemId}" : Name;

    [JsonIgnore]
    public string RankDisplay => RankType switch { "4" => "S", "3" => "A", "2" => "B", _ => "—" };
}

public sealed record GachaAccount
{
    [JsonConverter(typeof(GachaUidConverter))]
    public required string Uid { get; init; }
    public required int Timezone { get; init; }
    public string? Lang { get; init; }
    public required IReadOnlyList<GachaPull> List { get; init; }
}

public sealed record GachaPool(string Code, string Name, int PityLimit)
{
    public static IReadOnlyList<GachaPool> All { get; } = Array.AsReadOnly<GachaPool>(
        [new("2", "独家频段", 90), new("3", "音擎频段", 80), new("1", "常驻频段", 90),
            new("5", "邦布频段", 80), new("102", "独家重映", 90), new("103", "音擎回响", 80)]);

    public static bool SupportsUigf(string code) => code is "1" or "2" or "3" or "5";
}

public sealed record GachaProgress(string Pool, int Page, int TotalPulls);
public sealed record GachaMergeResult(IReadOnlyList<string> Uids, int AddedCount, int Conflicts = 0);
public sealed record GachaSighting(string Time, string ItemName, int Pulls, bool IsComplete)
{
    public string PullsDisplay => IsComplete ? $"{Pulls}" : $"≥ {Pulls}";
}

public sealed record GachaPoolSummary(
    GachaPool Pool,
    int TotalPulls,
    int? Pity,
    bool IsPityComplete,
    double? Average,
    int ACount,
    int BCount,
    int UnknownRanks,
    IReadOnlyList<GachaSighting> Sightings)
{
    public string PityDisplay => Pity switch
    {
        null => "—",
        int pity when IsPityComplete => $"{pity}",
        int pity => $"≥ {pity}"
    };

    public string AverageDisplay => Average is double average ? average.ToString("0.0") : "—";
    public int KnownSCount => Sightings.Count;
    public int PityProgress => Math.Clamp(Pity ?? 0, 0, Pool.PityLimit);
    public string PityLabel => Pity is null ? "—" : $"{PityDisplay} / {Pool.PityLimit}";
    public double AShare => TotalPulls == 0 ? 0 : (double)ACount / TotalPulls;
    public string RemainingDisplay => Pity is not int pity || pity >= Pool.PityLimit
        ? "—"
        : IsPityComplete ? $"{Math.Max(0, Pool.PityLimit - pity)} 抽" : $"最多 {Math.Max(0, Pool.PityLimit - pity)} 抽";
    public IReadOnlyList<GachaSighting> RecentSightings => Sightings.Take(18).ToArray();
    public IReadOnlyList<GachaRankTotal> Ranks =>
        [Rank("S", KnownSCount), Rank("A", ACount), Rank("B", BCount)];

    private GachaRankTotal Rank(string rank, int count) => new(rank, count, TotalPulls == 0 ? null : (double)count / TotalPulls);
}

public sealed record GachaRankTotal(string Rank, int Count, double? Share)
{
    public double Progress => Share ?? 0;
    public string Display => Share is double share ? $"{Count:N0} · {share:P1}" : "—";
}
