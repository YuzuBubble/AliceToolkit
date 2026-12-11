using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Wpf.Ui.Appearance;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Services.Gacha;
using AliceToolkit.Services.Notes;
using AliceToolkit.ViewModels;
using AliceToolkit.Views;
using AliceToolkit.Views.Pages;

namespace AliceToolkit;

public partial class App : Application
{
    private ServiceProvider? services;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            base.OnStartup(e);
            services = new ServiceCollection()
                .AddSingleton(TimeProvider.System)
                .AddSingleton<IConfigService, ConfigService>()
                .AddSingleton<ILauncherService, LauncherService>()
                .AddSingleton<IModService, ModService>()
                .AddSingleton<IGachaCacheReader, GachaCacheReader>()
                .AddSingleton<IGachaApiClient, GachaApiClient>()
                .AddSingleton<IGachaHistoryStore, GachaHistoryStore>()
                .AddSingleton<IUigfService, UigfService>()
                .AddSingleton<INoteCookieProtector, DpapiNoteCookieProtector>()
                .AddSingleton<INoteSettingsService, NoteSettingsService>()
                .AddSingleton<INoteApiClient, NoteApiClient>()
                .AddSingleton<INoteNotifier, DesktopNoteNotifier>()
                .AddSingleton<LaunchViewModel>()
                .AddSingleton<GachaViewModel>()
                .AddSingleton<NoteViewModel>()
                .AddSingleton<MainWindowViewModel>()
                .AddSingleton<MainWindow>()
                .AddTransient<LaunchPage>()
                .AddTransient<GachaPage>()
                .AddTransient<NotePage>()
                .AddTransient<AccountPage>()
                .AddTransient<SettingsPage>()
                .BuildServiceProvider();

            var theme = services.GetRequiredService<MainWindowViewModel>().Config.Theme;
            ApplicationThemeManager.Apply(
                theme == AppTheme.Light ? ApplicationTheme.Light : ApplicationTheme.Dark);

            MainWindow = services.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
        catch (Exception exception)
        {
            ErrorDialog.Show("应用启动失败", exception);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        services?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ErrorDialog.Show("界面发生未处理的异常", e.Exception);
        Shutdown(1);
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            ErrorDialog.Show("应用发生未处理的异常", exception);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        Dispatcher.BeginInvoke(() => ErrorDialog.Show("后台任务发生未处理的异常", e.Exception));
    }
}
