namespace AliceToolkit.Models;

public enum GameChannel
{
    Current,
    Official,
    Bilibili
}

public sealed record GameChannelStatus(GameChannel? Channel, string? Version, bool NeedsRecovery, string Detail)
{
    public static string DisplayName(GameChannel channel) => channel switch
    {
        GameChannel.Official => "官服",
        GameChannel.Bilibili => "B 服",
        _ => "当前渠道"
    };
}
