using AliceToolkit.Models.Samples;

namespace AliceToolkit.Services.Samples;

internal static class SampleStore
{
    public static List<PluginInfo> Plugins { get; } = [];
    public static PassportState Passport { get; } = new();
}
