namespace AliceToolkit.Models;

public enum GameChannel
{
    Current,
    Official,
    Bilibili,
    International
}

public sealed record GameChannelStatus(GameChannel? Channel, string? Version, bool NeedsRecovery, string Detail)
{
    public static string DisplayName(GameChannel channel) => channel switch
    {
        GameChannel.International => "国际服",
        GameChannel.Official => "官服",
        GameChannel.Bilibili => "B 服",
        _ => "当前渠道"
    };
}
