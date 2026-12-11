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
}

public sealed record GachaAccount
{
    [JsonConverter(typeof(GachaUidConverter))]
    public required string Uid { get; init; }
    public required int Timezone { get; init; }
    public string? Lang { get; init; }
    public required IReadOnlyList<GachaPull> List { get; init; }
}

public sealed record GachaPool(string Code, string Name)
{
    public static IReadOnlyList<GachaPool> All { get; } = Array.AsReadOnly<GachaPool>(
        [new("2", "独家频段"), new("3", "音擎频段"), new("1", "常驻频段"), new("5", "邦布频段")]);
}

public sealed record GachaProgress(string Pool, int Page, int TotalPulls);
public sealed record GachaMergeResult(IReadOnlyList<string> Uids, int AddedCount);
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
}
