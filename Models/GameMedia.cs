namespace AliceToolkit.Models;

internal sealed record GameIconAsset(string Name, string File, string Url);

internal sealed record OfficialAnnouncementAsset(
    int Id,
    string Title,
    string Tag,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    bool IsActivity,
    string File,
    string Url);

internal sealed record GameMediaManifest(
    string CapturedOn,
    GameIconAsset[] Icons,
    OfficialAnnouncementAsset[] Announcements);
