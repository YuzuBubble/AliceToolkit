using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Models;
using AliceToolkit.Services.Accounts;
using AliceToolkit.ViewModels;

namespace AliceToolkit.Views.Pages;

public partial class AccountPage : Page
{
    private readonly CommunityAccountsViewModel viewModel;
    private readonly ICommunityRoleClient roles;

    public AccountPage(CommunityAccountsViewModel viewModel, ICommunityRoleClient roles)
    {
        this.viewModel = viewModel;
        this.roles = roles;
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => viewModel.RefreshAccounts();

    private void OpenLogin(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: NoteRegion region } && Window.GetWindow(this) is { } owner)
        {
            ManualCookie.Clear();
            var login = new CommunitySignInWindow(region, roles, viewModel) { Owner = owner };
            login.ShowDialog();
        }
    }

    private void VerifyRole(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedAccount is not { } account || Window.GetWindow(this) is not { } owner) return;
        ManualCookie.Clear();
        new CommunitySignInWindow(account.Region, roles, viewModel, verify: true) { Owner = owner }.ShowDialog();
        viewModel.RefreshAccounts();
    }

    private void SaveManualBinding(object sender, RoutedEventArgs e)
    {
        if (viewModel.BindHoYoLabManually(ManualCookie.Password))
        {
            ManualCookie.Clear();
        }
    }

    private void RemoveAccount(object sender, RoutedEventArgs e)
    {
        if (viewModel.SelectedAccount is not { } account || Window.GetWindow(this) is not { } owner)
        {
            return;
        }
        var result = MessageBox.Show(owner, $"移除 UID {account.Uid} 在工具箱里的绑定？", "移除绑定",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (result == MessageBoxResult.Yes)
        {
            ManualCookie.Clear();
            viewModel.RemoveAccount(account.Id);
        }
    }
}
