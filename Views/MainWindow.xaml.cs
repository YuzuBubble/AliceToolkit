using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using Wpf.Ui;
using Wpf.Ui.Controls;
using AliceToolkit.Helpers;
using AliceToolkit.ViewModels;
using AliceToolkit.Views.Pages;

namespace AliceToolkit.Views;

public partial class MainWindow : FluentWindow
{
    private readonly MainWindowViewModel viewModel;
    private bool wasMaximized;

    public MainWindow(MainWindowViewModel viewModel, INavigationService navigation)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;

        Width = Math.Max(MinWidth, viewModel.Config.WindowWidth);
        Height = Math.Max(MinHeight, viewModel.Config.WindowHeight);
        wasMaximized = viewModel.Config.IsWindowMaximized;
        WindowState = wasMaximized ? WindowState.Maximized : WindowState.Normal;

        navigation.SetNavigationControl(Navigation);
        Loaded += OnLoaded;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState != WindowState.Minimized)
        {
            wasMaximized = WindowState == WindowState.Maximized;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        var bounds = RestoreBounds;
        if (!e.Cancel && !bounds.IsEmpty)
        {
            try
            {
                viewModel.SaveWindowSettings(bounds.Width, bounds.Height, wasMaximized);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                ErrorDialog.Show("保存配置失败", exception);
            }
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        if (!Navigation.Navigate(typeof(DashboardPage)))
        {
            throw new InvalidOperationException("无法打开首页。");
        }
    }
}
