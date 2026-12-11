using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.ViewModels;
using Wpf.Ui.Controls;

namespace AliceToolkit.Views.Pages;

public partial class LaunchPage : Page
{
    private readonly LaunchViewModel viewModel;

    public LaunchPage(LaunchViewModel viewModel)
    {
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await viewModel.InitializeAsync();
    }

    private void BrowseGame(object sender, RoutedEventArgs e)
    {
        if (LaunchPathDialogs.PickExecutable(Window.GetWindow(this), "选择游戏主程序",
            LauncherService.GameExecutableName, viewModel.GameExecutablePath) is { } path)
        {
            viewModel.GameExecutablePath = path;
        }
    }

    private void BrowseXxmi(object sender, RoutedEventArgs e)
    {
        if (LaunchPathDialogs.PickExecutable(Window.GetWindow(this), "选择 XXMI 启动器",
            LauncherService.XxmiExecutableName, viewModel.XxmiLauncherPath) is { } path)
        {
            viewModel.XxmiLauncherPath = path;
        }
    }

    private async void BrowseMods(object sender, RoutedEventArgs e)
    {
        if (LaunchPathDialogs.PickMods(Window.GetWindow(this), viewModel.ModsDirectory) is { } path)
        {
            viewModel.ModsDirectory = path;
            await viewModel.ReloadModsCommand.ExecuteAsync(null);
        }
    }

    private async void ToggleMod(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch { DataContext: ModIni mod } toggle)
        {
            var requested = toggle.IsChecked == true;
            toggle.GetBindingExpression(ToggleSwitch.IsCheckedProperty)?.UpdateTarget();
            await viewModel.SetModEnabledAsync(mod, requested);
        }
    }
}
