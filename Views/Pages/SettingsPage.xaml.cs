using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Helpers;
using AliceToolkit.Services;
using AliceToolkit.ViewModels;
using Microsoft.Win32;

namespace AliceToolkit.Views.Pages;

public partial class SettingsPage : Page
{
    private readonly SettingsViewModel viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
    }

    private void BrowseGame(object sender, RoutedEventArgs e)
    {
        if (LaunchPathDialogs.PickExecutable(Window.GetWindow(this), "选择游戏主程序",
            LauncherService.GameExecutableName, viewModel.Launch.GameExecutablePath) is { } path)
        {
            viewModel.Launch.GameExecutablePath = path;
        }
    }

    private void BrowseXxmi(object sender, RoutedEventArgs e)
    {
        if (LaunchPathDialogs.PickExecutable(Window.GetWindow(this), "选择 XXMI 启动器",
            LauncherService.XxmiExecutableName, viewModel.Launch.XxmiLauncherPath) is { } path)
        {
            viewModel.Launch.XxmiLauncherPath = path;
        }
    }

    private void BrowseMods(object sender, RoutedEventArgs e)
    {
        if (LaunchPathDialogs.PickMods(Window.GetWindow(this), viewModel.Launch.ModsDirectory) is { } path)
        {
            viewModel.Launch.ModsDirectory = path;
        }
    }

    private async void ExportSettings(object sender, RoutedEventArgs e)
    {
        if (viewModel.ExportSettingsCommand.IsRunning)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "导出启动设置",
            Filter = "JSON 文件|*.json",
            FileName = "AliceToolkit-启动设置.json",
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = true
        };
        var owner = Window.GetWindow(this);
        if ((owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) == true)
        {
            await viewModel.ExportSettingsCommand.ExecuteAsync(dialog.FileName);
        }
    }

    private void ResetSettings(object sender, RoutedEventArgs e)
    {
        const string message = "将清空游戏、XXMI 和 Mods 路径及启动参数，并恢复纯净官方启动模式。是否继续？";
        const string title = "重置启动设置";
        var owner = Window.GetWindow(this);
        var confirmed = owner is null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
            : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (confirmed == MessageBoxResult.Yes)
        {
            viewModel.ResetSettings();
        }
    }
}
