using System.Globalization;
using System.Text.Json.Serialization;

namespace AliceToolkit.Models;

public enum NoteRegion
{
    Mainland,
    Overseas
}

public enum NoteSignatureMode
{
    Ds2,
    Ds,
    None
}

public enum NoteEndpoint
{
    Activity,
    App
}

public sealed record NoteAccount
{
    public Guid Id { get; init; }
    public NoteRegion Region { get; init; }
    public string Uid { get; init; } = "";
    public string ServerId { get; init; } = "";
    public string ProtectedCookie { get; init; } = "";

    [JsonIgnore]
    public string DisplayName => $"{(Region == NoteRegion.Mainland ? "国服" : "国际服")} · {Uid} · {ServerId}" + (string.IsNullOrEmpty(ProtectedCookie) ? " · 待登录" : "");
}

public sealed record NoteApiParameters
{
    public string AppVersion { get; init; } = "";
    public string ClientType { get; init; } = "";
    public string Salt { get; init; } = "";
    public NoteSignatureMode SignatureMode { get; init; } = NoteSignatureMode.None;
    public NoteEndpoint Endpoint { get; init; }
}

public sealed record NoteReminderSettings
{
    public bool Enabled { get; init; }
    public int Threshold { get; init; } = 220;
}

public sealed record NoteSettings
{
    public IReadOnlyList<NoteAccount> Accounts { get; init; } = [];
    public Guid? SelectedAccountId { get; init; }
    public NoteApiParameters Mainland { get; init; } = new();
    public NoteApiParameters Overseas { get; init; } = new();
    public NoteReminderSettings Reminder { get; init; } = new();

    public NoteApiParameters ParametersFor(NoteRegion region) =>
        (region == NoteRegion.Mainland ? Mainland : Overseas) ?? new NoteApiParameters();
}

public sealed record NoteProgress(int? Current, int? Limit)
{
    public string Display =>
        $"{Current?.ToString(CultureInfo.InvariantCulture) ?? "—"} / {Limit?.ToString(CultureInfo.InvariantCulture) ?? "—"}";
}

public sealed record NoteSnapshot(
    DateTimeOffset CapturedAt,
    int? Energy,
    int? EnergyLimit,
    int? SecondsToFull,
    string? ScratchCard,
    string? VideoStore,
    NoteProgress DailyActivity,
    NoteProgress BountyCommission,
    bool IsMock = false);

public sealed record NoteEnergyState(int? Current, int? Limit, int? RemainingSeconds);

public sealed record NoteApiResult(int HttpStatus, int? Retcode, string? Message, NoteSnapshot? Snapshot)
{
    public bool IsSuccess => HttpStatus is >= 200 and < 300 && Retcode == 0 && Snapshot is not null;
}
