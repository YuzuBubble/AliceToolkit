using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Models;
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
