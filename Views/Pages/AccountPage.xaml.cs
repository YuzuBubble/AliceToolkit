using System.Windows;
using System.Windows.Controls;
using AliceToolkit.ViewModels;

namespace AliceToolkit.Views.Pages;

public partial class AccountPage : Page
{
    private readonly AccountViewModel viewModel;

    public AccountPage(AccountViewModel viewModel)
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

    private void RemoveProfile(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedProfile is not { } profile)
        {
            return;
        }

        const string title = "移除本地账号档案";
        var message = $"移除档案「{profile.Remark}」？";
        var result = Window.GetWindow(this) is { } owner
            ? MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
            : MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (result == MessageBoxResult.Yes)
        {
            viewModel.RemoveProfile(profile.Id);
        }
    }
}
