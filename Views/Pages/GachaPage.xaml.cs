using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using AliceToolkit.ViewModels;

namespace AliceToolkit.Views.Pages;

public partial class GachaPage : Page
{
    private readonly GachaViewModel viewModel;

    public GachaPage(GachaViewModel viewModel)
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

    private async void SyncPastedUrl(object sender, RoutedEventArgs e)
    {
        var link = ManualUrl.Password;
        ManualUrl.Clear();
        await viewModel.SyncCommand.ExecuteAsync(link);
    }

    private async void ImportUigf(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "导入 UIGF 调频记录",
            Filter = "UIGF JSON 文件|*.json",
            CheckFileExists = true
        };
        if (ShowDialog(dialog) == true)
        {
            await viewModel.ImportFileCommand.ExecuteAsync(dialog.FileName);
        }
    }

    private async void ExportUigf(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "导出 UIGF 调频记录",
            Filter = "UIGF JSON 文件|*.json",
            FileName = $"UIGF-绝区零-{viewModel.SelectedUid}.json",
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = true
        };
        if (ShowDialog(dialog) == true)
        {
            await viewModel.ExportFileCommand.ExecuteAsync(dialog.FileName);
        }
    }

    private bool? ShowDialog(CommonDialog dialog) =>
        Window.GetWindow(this) is { } owner ? dialog.ShowDialog(owner) : dialog.ShowDialog();
}
