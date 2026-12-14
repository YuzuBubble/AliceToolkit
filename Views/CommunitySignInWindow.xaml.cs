using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Models;
using AliceToolkit.Services.Accounts;
using AliceToolkit.ViewModels;
using Microsoft.Web.WebView2.Core;
using Wpf.Ui.Controls;

namespace AliceToolkit.Views;

public partial class CommunitySignInWindow : FluentWindow
{
    private static readonly string[] CookieNames =
    [
        "account_id_v2", "account_mid_v2", "cookie_token_v2", "ltuid_v2", "ltmid_v2", "ltoken_v2",
        "account_id", "cookie_token", "ltuid", "ltoken"
    ];

    private readonly NoteRegion region;
    private readonly CommunityLoginSite site;
    private readonly ICommunityRoleClient roles;
    private readonly CommunityAccountsViewModel accounts;
    private readonly CancellationTokenSource lifetime = new();
    private string? verifiedCookie;
    private bool ready;
    private bool busy;
    private readonly bool verificationMode;
    private bool closed;
    private int navigationVersion;

    public CommunitySignInWindow(NoteRegion region, ICommunityRoleClient roles, CommunityAccountsViewModel accounts, bool verify = false)
    {
        verificationMode = verify;
        this.region = region;
        this.roles = roles;
        this.accounts = accounts;
        site = CommunityLoginSite.For(region);
        InitializeComponent();
        Title = $"{site.Name} 官方登录";
        MaxWidth = Math.Max(MinWidth, SystemParameters.WorkArea.Width);
        MaxHeight = Math.Max(MinHeight, SystemParameters.WorkArea.Height);
        LoginInstructions.Text = region == NoteRegion.Mainland
            ? "点米游社网页右上角的头像，选择 App 扫码或手机验证码。遇到人机验证时请按网页提示完成。"
            : "在 HoYoLAB 官方网页用账号或邮箱登录。遇到人机验证时请按网页提示完成。";
        if (verify)
        {
            Title = $"{site.Name} 官方战绩验证";
            LoginInstructions.Text = "请登录所选角色对应的账号，按官方页面提示验证。完成后读取角色并更新绑定，再回到原页面手动刷新。";
        }
        SiteAddress.Text = (verify ? site.VerificationPage : site.Home).IdnHost;
    }

    private void OnBrowserSizeChanged(object sender, SizeChangedEventArgs e) =>
        Browser.ZoomFactor = Math.Clamp(e.NewSize.Width / 1280, 0.6, 1);

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        var token = lifetime.Token;
        try
        {
            var profileFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ZZZToolkit", "WebLogin");
            var environment = await CoreWebView2Environment.CreateAsync(null, profileFolder);
            token.ThrowIfCancellationRequested();
            var options = environment.CreateCoreWebView2ControllerOptions();
            options.ProfileName = $"AliceSignIn{Environment.ProcessId}";
            options.IsInPrivateModeEnabled = true;
            await Browser.EnsureCoreWebView2Async(environment, options);
            token.ThrowIfCancellationRequested();
            var core = Browser.CoreWebView2;
            if (!core.Profile.IsInPrivateModeEnabled)
            {
                throw new InvalidOperationException("无法建立独立的隐私登录会话。");
            }

            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.NavigationStarting += OnNavigationStarting;
            core.NavigationCompleted += OnNavigationCompleted;
            core.NewWindowRequested += OnNewWindowRequested;
            core.DownloadStarting += (_, args) => args.Cancel = true;
            core.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
            core.ProcessFailed += OnBrowserProcessFailed;
            core.Navigate((verificationMode ? site.VerificationPage : site.Home).AbsoluteUri);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            if (!closed)
            {
                StatusText.Text = "找不到 Microsoft Edge WebView2 运行时。请安装官方运行时后重新打开登录窗口。";
            }
        }
        catch (Exception error) when (IsLoginError(error) || error is OperationCanceledException)
        {
            if (!closed)
            {
                StatusText.Text = "无法打开独立登录窗口，请检查 WebView2 运行时与本地目录后重试。";
            }
        }
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!site.AllowsNavigation(e.Uri))
        {
            e.Cancel = true;
            StatusText.Text = "请在当前站点的官方页面完成登录和验证。";
            return;
        }

        navigationVersion++;
        SiteAddress.Text = new Uri(e.Uri).IdnHost;
        ready = false;
        ResetRoles();
        UpdateButtons();
    }

    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        ready = e.IsSuccess && e.HttpStatusCode < 400 && site.AllowsNavigation(Browser.Source?.AbsoluteUri);
        UpdateButtons();
        StatusText.Text = ready ? "登录后点击「读取已登录角色」。" : e.HttpStatusCode >= 400
            ? $"官方网页返回 HTTP {e.HttpStatusCode}，请稍后手动重试。"
            : $"官方网页未能加载（{e.WebErrorStatus}）。可关闭窗口后重开。";
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (e.IsUserInitiated && site.AllowsNavigation(e.Uri))
        {
            Browser.CoreWebView2.Navigate(e.Uri);
        }
    }

    private void OnBrowserProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        navigationVersion++;
        ready = false;
        ResetRoles();
        UpdateButtons();
        StatusText.Text = "官方页面已中断。请关闭窗口后重新打开。";
    }

    private void OpenHome(object sender, RoutedEventArgs e)
    {
        if (!busy && !closed) Browser.CoreWebView2?.Navigate(site.Home.AbsoluteUri);
    }

    private void OpenVerification(object sender, RoutedEventArgs e)
    {
        if (ready && !busy)
        {
            Browser.CoreWebView2.Navigate(site.VerificationPage.AbsoluteUri);
        }
    }

    private async void ReadRoles(object sender, RoutedEventArgs e)
    {
        if (!ready || busy)
        {
            return;
        }

        ResetRoles();
        await RunAsync(async token =>
        {
            var version = navigationVersion;
            var cookie = await ReadSessionCookieAsync(token);
            if (version != navigationVersion)
            {
                return;
            }
            if (cookie is null)
            {
                StatusText.Text = "尚未读取到官方登录状态。完成登录及页面要求的验证，再点击读取角色。";
                return;
            }

            var found = await roles.ReadRolesAsync(region, cookie, token);
            if (version != navigationVersion || closed)
            {
                return;
            }
            verifiedCookie = cookie;
            RolePicker.ItemsSource = found;
            RolePicker.SelectedIndex = found.Count > 0 ? 0 : -1;
            StatusText.Text = found.Count == 0 ? "该站点账号尚未绑定对应区服的《绝区零》角色。" : "选择角色后点击「绑定所选角色」。";
        });
    }

    private async void BindRole(object sender, RoutedEventArgs e)
    {
        if (!ready || busy || verifiedCookie is not { } originalCookie || RolePicker.SelectedItem is not CommunityRole role)
        {
            return;
        }

        await RunAsync(async token =>
        {
            var version = navigationVersion;
            var currentCookie = await ReadSessionCookieAsync(token);
            if (version != navigationVersion)
            {
                return;
            }
            if (currentCookie != originalCookie)
            {
                ResetRoles();
                StatusText.Text = "登录状态已变化，请重新读取角色。";
                return;
            }

            if (accounts.BindRole(region, role, originalCookie))
            {
                DialogResult = true;
            }
            else
            {
                StatusText.Text = accounts.Status;
            }
        });
    }

    private async Task<string?> ReadSessionCookieAsync(CancellationToken token)
    {
        string? fallback = null;
        foreach (var scope in site.CookieScopes)
        {
            var available = await Browser.CoreWebView2.CookieManager.GetCookiesAsync(scope);
            token.ThrowIfCancellationRequested();
            var cookies = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var cookie in available.Where(cookie => CookieNames.Contains(cookie.Name, StringComparer.Ordinal) &&
                cookie.Value.Length > 0 && cookie.Value.All(c => c is > ' ' and <= '~' && c != ';')))
            {
                cookies.TryAdd(cookie.Name, cookie.Value);
            }
            if (!(cookies.ContainsKey("cookie_token_v2") && cookies.ContainsKey("account_id_v2")) &&
                !(cookies.ContainsKey("cookie_token") && cookies.ContainsKey("account_id")))
            {
                continue;
            }
            var header = string.Join("; ", CookieNames.Where(cookies.ContainsKey).Select(name => $"{name}={cookies[name]}"));
            if (cookies.ContainsKey("ltoken_v2") || cookies.ContainsKey("ltoken"))
            {
                return header;
            }
            fallback ??= header;
        }
        return fallback;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        var token = lifetime.Token;
        busy = true;
        UpdateButtons();
        try
        {
            StatusText.Text = "正在检查官方登录状态…";
            await action(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "请求超时。请检查官方网页的登录状态，稍后手动重试。";
        }
        catch (CommunityRoleRequestException error)
        {
            StatusText.Text = error.Message;
        }
        catch (Exception error) when (IsLoginError(error))
        {
            if (!closed)
            {
                StatusText.Text = "无法读取角色，请检查登录状态与网络后重试。";
            }
        }
        finally
        {
            busy = false;
            if (!closed)
            {
                UpdateButtons();
            }
        }
    }

    private void ResetRoles()
    {
        verifiedCookie = null;
        RolePicker.ItemsSource = null;
    }

    private void OnRoleSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BindButton is not null)
        {
            UpdateButtons();
        }
    }

    private void UpdateButtons()
    {
        ReadRolesButton.IsEnabled = ready && !busy;
        HomeButton.IsEnabled = Browser.CoreWebView2 is not null && !busy;
        VerificationButton.IsEnabled = ready && !busy;
        RolePicker.IsEnabled = ready && !busy && verifiedCookie is not null;
        BindButton.IsEnabled = RolePicker.IsEnabled && RolePicker.SelectedItem is CommunityRole;
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        lifetime.Cancel();
        lifetime.Dispose();
        verifiedCookie = null;
        Browser.Dispose();
        base.OnClosed(e);
    }

    private static bool IsLoginError(Exception error) => error is IOException or UnauthorizedAccessException or
        InvalidOperationException or COMException or HttpRequestException or JsonException or ArgumentException;
}
