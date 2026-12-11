using System.Text.Json.Serialization;

namespace AliceToolkit.Models;

public sealed record LocalAccountProfile
{
    public Guid Id { get; init; }
    public NoteRegion Region { get; init; }
    public string Remark { get; init; } = "";
    public string? Uid { get; init; }

    [JsonIgnore]
    public string DisplayName => Uid is null ? Remark : $"{Remark} · UID {Uid}";
}

public sealed record AccountProfiles
{
    public IReadOnlyList<LocalAccountProfile> Items { get; init; } = [];
    public Guid? SelectedId { get; init; }
}

public sealed record RegistryEntryName(string Name, string Category);

public sealed record RegistryDiagnostic(
    string Path,
    bool Exists,
    bool HasLegacyValueNames,
    IReadOnlyList<RegistryEntryName> Entries);
