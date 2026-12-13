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

    private async void ExportPortable(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "迁移文件|*.json", FileName = "AliceToolkit-迁移.json" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            await viewModel.TransferAsync(dialog.FileName, false);
    }

    private async void ImportPortable(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "迁移文件|*.json" };
        var owner = Window.GetWindow(this);
        if (dialog.ShowDialog(owner) == true && MessageBox.Show(owner,
            "将覆盖已保存的偏好和同 ID 档案，合并角色并保留本机登录状态。尚未保存的启动编辑会丢失。继续吗？",
            "导入设置与账号", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            await viewModel.TransferAsync(dialog.FileName, true);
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
