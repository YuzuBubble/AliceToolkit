namespace AliceToolkit.Models;

public enum AppTheme
{
    Dark,
    Light
}

public sealed record AppConfig
{
    public string GameExecutablePath { get; init; } = string.Empty;
    public string XxmiLauncherPath { get; init; } = string.Empty;
    public string[] GameLaunchArguments { get; init; } = [];
    public string[] XxmiLaunchArguments { get; init; } = [];
    public LaunchSettings Launch { get; init; } = new();
    public NoteSettings Notes { get; init; } = new();
    public AccountProfiles AccountProfiles { get; init; } = new();
    public AppTheme Theme { get; init; } = AppTheme.Dark;
    public double WindowWidth { get; init; } = 1100;
    public double WindowHeight { get; init; } = 720;
    public bool IsWindowMaximized { get; init; }
}
