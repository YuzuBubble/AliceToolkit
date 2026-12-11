using System.Windows;
using System.Windows.Controls;
using AliceToolkit.ViewModels;

namespace AliceToolkit.Views.Pages;

public partial class NotePage : Page
{
    private readonly NoteViewModel viewModel;

    public NotePage(NoteViewModel viewModel)
    {
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        viewModel.Initialize();
    }

    private void SaveAccount(object sender, RoutedEventArgs e)
    {
        if (viewModel.SaveAccount(CookieInput.Password))
        {
            CookieInput.Clear();
        }
    }

    private void RemoveAccount(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedAccount is not { } account)
        {
            return;
        }

        var message = $"移除 UID {account.Uid} 及其本地保存的 Cookie？";
        const string title = "移除便笺账号";
        var result = Window.GetWindow(this) is { } owner
            ? MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
            : MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (result == MessageBoxResult.Yes)
        {
            CookieInput.Clear();
            viewModel.RemoveSelectedAccount();
        }
    }

    private void ClearCookieInput(object sender, RoutedEventArgs e) => CookieInput.Clear();

    private void OnAccountChanged(object sender, SelectionChangedEventArgs e) => CookieInput?.Clear();
}
