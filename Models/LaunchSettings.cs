namespace AliceToolkit.Models;

public enum GameLaunchMode
{
    Official,
    Xxmi
}

public sealed record LaunchSettings
{
    public GameLaunchMode Mode { get; init; }
    public GameChannel TargetChannel { get; init; }
    public string ModsDirectory { get; init; } = string.Empty;
    public bool PopupWindow { get; init; }
    public bool UseCustomResolution { get; init; }
    public string ScreenWidth { get; init; } = "1920";
    public string ScreenHeight { get; init; } = "1080";
    public string ExtraArguments { get; init; } = string.Empty;
}

public sealed record LaunchPaths(string GameExecutable, string XxmiExecutable, string ModsDirectory);

public sealed record LaunchCommand(string Executable, IReadOnlyList<string> Arguments)
{
    public GameChannel ExpectedChannel { get; init; }
}
