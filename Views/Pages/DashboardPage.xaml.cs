using System.Windows;
using System.Windows.Controls;
using AliceToolkit.ViewModels;

namespace AliceToolkit.Views.Pages;

public partial class DashboardPage : Page
{
    private readonly DashboardViewModel viewModel;

    public DashboardPage(DashboardViewModel viewModel)
    {
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await viewModel.RefreshAsync();
}
