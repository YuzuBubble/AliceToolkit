using System.IO;
using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.ViewModels;
using Microsoft.Win32;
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
        if (PickExecutable("选择游戏主程序", LauncherService.GameExecutableName, viewModel.GameExecutablePath) is { } path)
        {
            viewModel.GameExecutablePath = path;
        }
    }

    private void BrowseXxmi(object sender, RoutedEventArgs e)
    {
        if (PickExecutable("选择 XXMI 启动器", LauncherService.XxmiExecutableName, viewModel.XxmiLauncherPath) is { } path)
        {
            viewModel.XxmiLauncherPath = path;
        }
    }

    private async void BrowseMods(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "选择 ZZMI Mods 目录" };
        if (Directory.Exists(viewModel.ModsDirectory))
        {
            dialog.InitialDirectory = viewModel.ModsDirectory;
        }

        if (ShowDialog(dialog) == true)
        {
            viewModel.ModsDirectory = dialog.FolderName;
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

    private string? PickExecutable(string title, string fileName, string currentPath)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = $"{fileName}|{fileName}", CheckFileExists = true };
        if (File.Exists(currentPath))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(currentPath)!;
            dialog.FileName = Path.GetFileName(currentPath);
        }

        return ShowDialog(dialog) == true ? dialog.FileName : null;
    }

    private bool? ShowDialog(CommonDialog dialog) =>
        Window.GetWindow(this) is { } owner ? dialog.ShowDialog(owner) : dialog.ShowDialog();
}
