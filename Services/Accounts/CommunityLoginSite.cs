using AliceToolkit.Models;

namespace AliceToolkit.Services.Accounts;

internal sealed class CommunityLoginSite(
    string name, string home, string roles, string verificationPage, string referrer,
    IReadOnlyList<string> cookieScopes, IReadOnlyList<string> navigationHosts)
{
    private static readonly CommunityLoginSite Mainland = new(
        "米游社", "https://www.miyoushe.com/zzz/",
        "https://passport-api.mihoyo.com/binding/api/getUserGameRolesByCookieToken?game_biz=nap_cn",
        "https://act.mihoyo.com/app/mihoyo-zzz-game-record/m.html", "https://act.mihoyo.com/",
        ["https://www.miyoushe.com/", "https://passport-api.miyoushe.com/", "https://act.mihoyo.com/", "https://passport-api.mihoyo.com/"],
        ["miyoushe.com", "www.miyoushe.com", "passport-api.miyoushe.com", "user.mihoyo.com", "account.mihoyo.com", "act.mihoyo.com"]);

    private static readonly CommunityLoginSite Overseas = new(
        "HoYoLAB", "https://www.hoyolab.com/",
        "https://api-account-os.hoyolab.com/binding/api/getUserGameRolesByCookieToken?game_biz=nap_global",
        "https://act.hoyolab.com/app/zzz-game-record/m.html#/zzz", "https://act.hoyolab.com/",
        ["https://www.hoyolab.com/", "https://api-account-os.hoyolab.com/", "https://act.hoyolab.com/"],
        ["hoyolab.com", "www.hoyolab.com", "act.hoyolab.com", "account.hoyoverse.com", "act.hoyoverse.com"]);

    public string Name { get; } = name;
    public Uri Home { get; } = new(home);
    public Uri Roles { get; } = new(roles);
    public Uri VerificationPage { get; } = new(verificationPage);
    public Uri Referrer { get; } = new(referrer);
    public IReadOnlyList<string> CookieScopes { get; } = cookieScopes;

    public static CommunityLoginSite For(NoteRegion region) => region switch
    {
        NoteRegion.Mainland => Mainland,
        NoteRegion.Overseas => Overseas,
        _ => throw new ArgumentOutOfRangeException(nameof(region))
    };

    public bool AllowsNavigation(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
        navigationHosts.Contains(uri.IdnHost, StringComparer.OrdinalIgnoreCase);
}
