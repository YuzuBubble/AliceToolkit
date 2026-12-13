using System.Windows;
using System.Windows.Controls;
using AliceToolkit.ViewModels;
using AliceToolkit.Services;

namespace AliceToolkit.Views.Pages;

public partial class NotePage : Page
{
    private readonly NoteViewModel viewModel;
    private readonly PageNavigator navigation;

    public NotePage(NoteViewModel viewModel, PageNavigator navigation)
    {
        this.viewModel = viewModel;
        this.navigation = navigation;
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => viewModel.Initialize();

    private void OpenAccounts(object sender, RoutedEventArgs e) => navigation.Navigate(typeof(AccountPage));
}
