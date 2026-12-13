namespace AliceToolkit.Models;

public sealed record MiYouSheTuningStats(
    string Uid,
    string GameVersion,
    DateTimeOffset FetchedAt,
    IReadOnlyList<MiYouShePoolStats> Pools);

public sealed record MiYouShePoolStats(
    GachaPool Pool,
    int TotalPulls,
    int SCount,
    int? Pity,
    int? RemainingToS,
    IReadOnlyList<GachaSighting> Sightings,
    bool HasCompleteSightings)
{
    public string PityLabel => Pity is { } pity ? $"{pity} 抽" : "—";
    public string RemainingLabel => RemainingToS is { } remaining ? $"最多再抽 {remaining} 次必出 S 级" : "";
    public double PityProgress => Math.Min(Pity ?? 0, ProgressLimit);
    public double ProgressLimit => Pity is { } pity && RemainingToS is { } remaining
        ? Math.Max(1, (double)pity + remaining)
        : Pool.PityLimit;
    public string AverageDisplay => HasCompleteSightings && Sightings.Count > 0
        ? Sightings.Average(sighting => sighting.Pulls).ToString("0.0")
        : "—";
}
