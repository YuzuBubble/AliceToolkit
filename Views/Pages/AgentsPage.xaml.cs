using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Services;
using AliceToolkit.ViewModels;
using AliceToolkit.Views.Pages.Library;

namespace AliceToolkit.Views.Pages;

public partial class AgentsPage : Page
{
    private readonly PageNavigator navigator;

    public AgentsPage(AgentsViewModel model, PageNavigator navigator)
    {
        InitializeComponent();
        this.navigator = navigator;
        DataContext = model;
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(model.Agents))
                Gallery.Content = model.Agents.Count == 0 ? null : AgentGallery.Build(model.Agents);
        };
        Loaded += (_, _) => model.Reload();
        Unloaded += (_, _) => model.SyncCommand.Cancel();
    }

    private void OpenAccounts(object sender, RoutedEventArgs e) => navigator.Navigate(typeof(AccountPage));
}
