using AliceToolkit.Helpers;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Gacha;

public static class GachaStatistics
{
    public static IReadOnlyList<GachaPoolSummary> Analyze(GachaAccount account)
    {
        var pools = account.List.ToLookup(pull => pull.GachaType, StringComparer.Ordinal);
        return GachaPool.All.Select(pool => AnalyzePool(pool, pools[pool.Code])).ToArray();
    }

    private static GachaPoolSummary AnalyzePool(GachaPool pool, IEnumerable<GachaPull> history)
    {
        var pulls = history.OrderBy(pull => pull.Time, StringComparer.Ordinal).ThenBy(GachaJson.NumericId).ToArray();
        var sightings = new List<GachaSighting>();
        var observed = 0;
        var previousSConfirmed = false;
        var aCount = 0;
        var bCount = 0;
        var unknown = 0;

        foreach (var pull in pulls)
        {
            observed++;
            switch (pull.RankType)
            {
                case "4":
                    sightings.Add(new GachaSighting(pull.Time, pull.DisplayName, observed, previousSConfirmed));
                    observed = 0;
                    previousSConfirmed = true;
                    break;
                case "3":
                    aCount++;
                    break;
                case "2":
                    bCount++;
                    break;
                default:
                    unknown++;
                    previousSConfirmed = false;
                    observed = 0;
                    break;
            }
        }

        var intervals = sightings.Where(sighting => sighting.IsComplete).Select(sighting => sighting.Pulls).ToArray();
        sightings.Reverse();
        return new GachaPoolSummary(pool, pulls.Length, pulls.Length == 0 ? null : observed, previousSConfirmed,
            intervals.Length == 0 ? null : intervals.Average(), aCount, bCount, unknown, sightings);
    }
}
