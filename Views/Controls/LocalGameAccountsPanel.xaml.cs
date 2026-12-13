using System.Windows;
using System.Windows.Controls;
using AliceToolkit.ViewModels;

namespace AliceToolkit.Views.Controls;

public partial class LocalGameAccountsPanel : UserControl
{
    public LocalGameAccountsPanel() => InitializeComponent();

    private void RemoveProfile(object sender, RoutedEventArgs e)
    {
        if (DataContext is not AccountViewModel viewModel || viewModel.SelectedProfile is not { } profile)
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
