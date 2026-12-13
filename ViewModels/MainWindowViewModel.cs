using CommunityToolkit.Mvvm.ComponentModel;
using AliceToolkit.Models;
using AliceToolkit.Services;

namespace AliceToolkit.ViewModels;

public sealed class MainWindowViewModel(IConfigService configService) : ObservableObject
{
    private AppConfig config = configService.Load();

    public AppConfig Config
    {
        get => config;
        private set => SetProperty(ref config, value);
    }

    public void SaveTheme(AppTheme theme)
    {
        var updated = configService.Load() with { Theme = theme };
        configService.Save(updated);
        Config = updated;
    }

    public void SaveWindowSettings(double width, double height, bool isMaximized)
    {
        var updated = configService.Load() with
        {
            WindowWidth = width,
            WindowHeight = height,
            IsWindowMaximized = isMaximized
        };

        configService.Save(updated);
        Config = updated;
    }
}
