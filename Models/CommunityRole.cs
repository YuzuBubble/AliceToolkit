namespace AliceToolkit.Models;

public sealed record CommunityRole(string Uid, string ServerId, string ServerName, string Nickname)
{
    public string DisplayName => string.IsNullOrWhiteSpace(Nickname)
        ? $"{ServerName} · UID {Uid}"
        : $"{Nickname} · {ServerName} · UID {Uid}";
}
