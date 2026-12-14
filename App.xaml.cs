using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Wpf.Ui.Abstractions;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Services.Accounts;
using AliceToolkit.Services.Channels;
using AliceToolkit.Services.Gacha;
using AliceToolkit.Services.Notes;
using AliceToolkit.ViewModels;
using AliceToolkit.Views;
using AliceToolkit.Views.Pages;

namespace AliceToolkit;

public partial class App : Application
{
    private readonly IRuntimeLogService runtimeLog = new RuntimeLogService(TimeProvider.System);
    private ServiceProvider? services;

    public App()
    {
        ScrollBarBehavior.Install();
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            base.OnStartup(e);
            runtimeLog.Write("启动爱丽丝工具箱");
            services = new ServiceCollection()
                .AddSingleton(TimeProvider.System)
                .AddSingleton<IConfigService, ConfigService>()
                .AddSingleton(runtimeLog)
                .AddSingleton<IAccountProfileService, AccountProfileService>()
                .AddSingleton<ICommunityRoleClient, CommunityRoleClient>()
                .AddSingleton<IRegistryDiagnosticService, RegistryDiagnosticService>()
                .AddSingleton<ISettingsTransferService, SettingsTransferService>()
                .AddSingleton<ILaunchSettingsService, LaunchSettingsService>()
                .AddSingleton<INavigationViewPageProvider, NavigationPageProvider>()
                .AddSingleton<PageNavigator>()
                .AddSingleton<ILauncherService, LauncherService>()
                .AddSingleton<OfficialChannelCatalog>()
                .AddSingleton<IGameChannelService, GameChannelService>()
                .AddSingleton<IModService, ModService>()
                .AddSingleton<IGachaCacheReader, GachaCacheReader>()
                .AddSingleton<IGachaApiClient, GachaApiClient>()
                .AddSingleton<IMiYouSheGachaClient, MiYouSheGachaClient>()
                .AddSingleton<IGachaHistoryStore, GachaHistoryStore>()
                .AddSingleton<IUigfService, UigfService>()
                .AddSingleton<INoteCookieProtector, DpapiNoteCookieProtector>()
                .AddSingleton<INoteSettingsService, NoteSettingsService>()
                .AddSingleton<INoteApiClient, NoteApiClient>()
                .AddSingleton<INoteNotifier, DesktopNoteNotifier>()
                .AddSingleton<LaunchViewModel>()
                .AddSingleton<DashboardViewModel>()
                .AddSingleton<GachaViewModel>()
                .AddTransient<AgentsViewModel>()
                .AddSingleton<NoteViewModel>()
                .AddSingleton<AccountViewModel>()
                .AddSingleton<CommunityAccountsViewModel>()
                .AddSingleton<SettingsViewModel>()
                .AddSingleton<MainWindowViewModel>()
                .AddSingleton<MainWindow>()
                .AddTransient<DashboardPage>()
                .AddTransient<LaunchPage>()
                .AddTransient<GachaPage>()
                .AddTransient<AgentsPage>()
                .AddTransient<NotePage>()
                .AddTransient<AccountPage>()
                .AddTransient<SettingsPage>()
                .BuildServiceProvider();

            var theme = services.GetRequiredService<MainWindowViewModel>().Config.Theme;
            ThemeService.Apply(theme == AppTheme.Dark);

            MainWindow = services.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
        catch (Exception exception)
        {
            runtimeLog.Write("应用启动失败", exception);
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
        runtimeLog.Write("退出爱丽丝工具箱");
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        runtimeLog.Write("界面发生未处理的异常", e.Exception);
        ErrorDialog.Show("界面发生未处理的异常", e.Exception);
        Shutdown(1);
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            runtimeLog.Write("应用发生未处理的异常", exception);
            ErrorDialog.Show("应用发生未处理的异常", exception);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        runtimeLog.Write("后台任务发生未处理的异常", e.Exception);
        Dispatcher.BeginInvoke(() => ErrorDialog.Show("后台任务发生未处理的异常", e.Exception));
    }
}
