using System.Text.Json.Serialization;

namespace AliceToolkit.Models;

public sealed record UigfInfo
{
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public required long ExportTimestamp { get; init; }
    public required string ExportApp { get; init; }
    public required string ExportAppVersion { get; init; }
    public required string Version { get; init; }
}

public sealed record UigfDocument
{
    public required UigfInfo Info { get; init; }
    public required IReadOnlyList<GachaAccount> Nap { get; init; }
}
