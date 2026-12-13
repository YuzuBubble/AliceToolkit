using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.ViewModels;
using AliceToolkit.Views.Pages;
using Wpf.Ui.Abstractions;
using SymbolIcon = Wpf.Ui.Controls.SymbolIcon;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace AliceToolkit.Views;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private sealed record NavEntry(string Route, string Label, string? Artwork, SymbolRegular FallbackIcon, int Group, string? Header = null);

    private static readonly NavEntry[] MainEntries =
    {
        new("home", "主页", "艾米莉安", SymbolRegular.Home24, 0),

        new("passport", "绳网通行证", "绳网信用", SymbolRegular.PersonCircle24, 1),
        new("feedback", "反馈中心", "「彼佛斯」的回信", SymbolRegular.ChatBubblesQuestion24, 1),
        new("plugins", "插件扩展", "邦布系统控件", SymbolRegular.PuzzlePiece24, 1),

        new("launch", "游戏启动", "原装母带", SymbolRegular.Rocket24, 2, "工具"),
        new("gacha", "调频记录", "加密母带", SymbolRegular.Sparkle24, 2, "工具"),
        new("achievements", "成就管理", "调查协会纪念币", SymbolRegular.Trophy24, 2, "工具"),
        new("notes", "实时便笺", "以太电池", SymbolRegular.Note24, 2, "工具"),
        new("agents", "我的代理人", "爱丽丝", SymbolRegular.People24, 2, "工具"),
        new("inventory", "仓库背包", "丁尼", SymbolRegular.Box24, 2, "工具"),
        new("cultivation", "养成计划", "资深调查员记录", SymbolRegular.ArrowTrendingLines24, 2, "工具"),

        new("defense", "式舆防卫战", "调查业绩", SymbolRegular.Shield24, 3, "周期"),
        new("assault", "危局强袭战", "「霸主侵蚀体·庞培」", SymbolRegular.Flash24, 3, "周期"),
        new("hollow", "零号空洞", "零号业绩", SymbolRegular.Target24, 3, "周期"),

        new("agentWiki", "代理人图鉴", "「11号」", SymbolRegular.BookOpen24, 4, "数据"),
        new("engineWiki", "音擎图鉴", "深海访客", SymbolRegular.Wrench24, 4, "数据"),
        new("enemyWiki", "敌人图鉴", "恶名·死路屠夫", SymbolRegular.Bug24, 4, "数据"),
    };

    private static readonly NavEntry[] FooterEntries =
    {
        new("accounts", "账号管理", null, SymbolRegular.PersonAccounts24, 9),
        new("settings", "设置", null, SymbolRegular.Settings24, 9),
    };

    private static readonly IReadOnlyDictionary<string, Type> LivePages = new Dictionary<string, Type>
    {
        ["home"] = typeof(DashboardPage),
        ["launch"] = typeof(LaunchPage),
        ["gacha"] = typeof(GachaPage),
        ["notes"] = typeof(NotePage),
        ["accounts"] = typeof(AccountPage),
        ["settings"] = typeof(SettingsPage)
    };

    private readonly Dictionary<string, RadioButton> _navButtons = new();
    private readonly List<TextBlock> _navLabels = new();
    private readonly List<(TextBlock Text, Border Line)> _groupHeaders = new();
    private readonly Dictionary<string, object> _pages = new();
    private readonly DispatcherTimer _toastTimer;
    private readonly MainWindowViewModel _viewModel;
    private readonly INavigationViewPageProvider _pageProvider;
    private bool _wasMaximized;
    private string? _current;
    private bool _collapsed;

    public MainWindow(MainWindowViewModel viewModel, INavigationViewPageProvider pageProvider, PageNavigator navigator)
    {
        _viewModel = viewModel;
        _pageProvider = pageProvider;
        InitializeComponent();
        Width = Math.Max(MinWidth, _viewModel.Config.WindowWidth);
        Height = Math.Max(MinHeight, _viewModel.Config.WindowHeight);
        _wasMaximized = _viewModel.Config.IsWindowMaximized;
        WindowState = _wasMaximized ? WindowState.Maximized : WindowState.Normal;
        BuildNavigation();

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.8) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            FadeToast(0);
        };

        Loaded += (_, _) =>
        {
            if (_current is null) Navigate("home");
            UpdateThemeButton();
            UpdateMaximizeGlyph();
        };
        navigator.Requested += NavigatePage;
        navigator.RouteRequested += Navigate;
        ThemeService.Changed += UpdateThemeButton;
        Closed += (_, _) =>
        {
            _toastTimer.Stop();
            navigator.Requested -= NavigatePage;
            navigator.RouteRequested -= Navigate;
            ThemeService.Changed -= UpdateThemeButton;
        };
        PageHost.Navigated += (_, _) =>
        {
            while (PageHost.RemoveBackEntry() is not null)
            {
            }
            PlayPageTransition();
        };
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState != WindowState.Minimized)
        {
            _wasMaximized = WindowState == WindowState.Maximized;
            UpdateMaximizeGlyph();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || RestoreBounds.IsEmpty)
        {
            return;
        }

        try
        {
            _viewModel.SaveWindowSettings(RestoreBounds.Width, RestoreBounds.Height, _wasMaximized);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            ErrorDialog.Show("保存配置失败", error);
        }
    }

    private void UpdateMaximizeGlyph()
    {
        if (MaxGlyph is not null)
        {
            MaxGlyph.Text = _wasMaximized ? "\uE923" : "\uE922";
        }
    }

    // ───────── 导航 ─────────

    private void BuildNavigation()
    {
        var lastGroup = -1;
        foreach (var entry in MainEntries)
        {
            if (entry.Group != lastGroup && lastGroup != -1)
            {
                if (entry.Header is null)
                {
                    var sep = new Border { Height = 1, Margin = new Thickness(8, 6, 8, 6) };
                    sep.SetResourceReference(Border.BackgroundProperty, "StrokeBrush");
                    NavHost.Children.Add(sep);
                }
                else
                {
                    NavHost.Children.Add(CreateHeader(entry.Header));
                }
            }

            lastGroup = entry.Group;
            NavHost.Children.Add(CreateNavButton(entry));
        }

        foreach (var entry in FooterEntries)
        {
            FooterHost.Children.Add(CreateNavButton(entry));
        }
    }

    private Grid CreateHeader(string text)
    {
        var grid = new Grid { Height = 30, Margin = new Thickness(0, 6, 0, 0) };
        var label = new TextBlock
        {
            Text = text,
            FontSize = 12,
            Margin = new Thickness(14, 0, 0, 2),
            VerticalAlignment = VerticalAlignment.Bottom
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");

        var line = new Border
        {
            Height = 1,
            Margin = new Thickness(8, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed
        };
        line.SetResourceReference(Border.BackgroundProperty, "StrokeBrush");

        grid.Children.Add(label);
        grid.Children.Add(line);
        _groupHeaders.Add((label, line));
        return grid;
    }

    private RadioButton CreateNavButton(NavEntry entry)
    {
        var artwork = entry.Artwork is { } name ? GameMediaCatalog.Icon(name) : null;
        var icon = new Border
        {
            Width = 24,
            Height = 24,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Child = artwork is not null
                ? new Image { Source = artwork, Stretch = Stretch.Uniform }
                : new SymbolIcon
                {
                    Symbol = entry.FallbackIcon,
                    FontSize = 16,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
        };
        RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);

        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        var label = new TextBlock
        {
            Text = entry.Label,
            Margin = new Thickness(9, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        panel.Children.Add(icon);
        panel.Children.Add(label);
        _navLabels.Add(label);

        var button = new RadioButton
        {
            Style = (Style)FindResource("NavItemStyle"),
            GroupName = "AliceNav",
            Content = panel,
            Tag = entry.Route,
            ToolTip = entry.Label
        };
        AutomationProperties.SetName(button, entry.Label);
        ToolTipService.SetIsEnabled(button, false);
        ToolTipService.SetPlacement(button, PlacementMode.Right);
        button.Click += (_, _) => Navigate(entry.Route);

        _navButtons[entry.Route] = button;
        return button;
    }

    public void Navigate(string route)
    {
        if (!_navButtons.TryGetValue(route, out var button))
        {
            Notify($"未找到页面：{route}");
            return;
        }

        button.IsChecked = true;
        if (_current == route)
        {
            return;
        }

        _current = route;
        var keepPage = LivePages.ContainsKey(route);
        if (!keepPage || !_pages.TryGetValue(route, out var page))
        {
            page = CreatePage(route);
            if (keepPage) _pages[route] = page;
        }

        PageHost.Navigate(page);
    }

    private void NavigatePage(Type pageType)
    {
        var route = LivePages.FirstOrDefault(entry => entry.Value == pageType).Key;
        if (route is not null) Navigate(route);
    }

    private object CreatePage(string route)
    {
        if (LivePages.TryGetValue(route, out var pageType))
        {
            return _pageProvider.GetPage(pageType) ?? throw new InvalidOperationException($"未注册页面 {pageType.Name}。");
        }

        return ProgressPages.Routes.Contains(route, StringComparer.Ordinal)
            ? ProgressPages.Create(route, Navigate, Notify)
            : LibraryPages.Create(route, Navigate, Notify);
    }

    private void PlayPageTransition()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        PageHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
        if (PageHost.RenderTransform is TranslateTransform t)
        {
            t.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
        }
    }

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        _collapsed = !_collapsed;
        Sidebar.BeginAnimation(WidthProperty, new DoubleAnimation(_collapsed ? 54 : 205, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });

        foreach (var (text, line) in _groupHeaders)
        {
            text.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
            line.Visibility = _collapsed ? Visibility.Visible : Visibility.Collapsed;
        }

        foreach (var button in _navButtons.Values)
        {
            ToolTipService.SetIsEnabled(button, _collapsed);
        }

        foreach (var label in _navLabels)
        {
            label.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        var query = SearchBox.Text.Trim();
        if (query.Length == 0)
        {
            return;
        }

        var hit = MainEntries.Concat(FooterEntries).FirstOrDefault(x =>
            x.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            x.Route.Contains(query, StringComparison.OrdinalIgnoreCase));

        if (hit is null)
        {
            Notify($"没有与「{query}」匹配的功能");
            return;
        }

        SearchBox.Text = string.Empty;
        Navigate(hit.Route);
    }

    // ───────── 通知 ─────────

    public void Notify(string message)
    {
        ToastText.Text = message;
        FadeToast(1);
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void FadeToast(double to) =>
        Toast.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(180)));

    // ───────── 标题栏 ─────────

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel.SaveTheme(ThemeService.IsDark ? AppTheme.Light : AppTheme.Dark);
            ThemeService.Apply(_viewModel.Config.Theme == AppTheme.Dark);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Notify($"无法保存主题。{error.Message}");
        }
    }

    private void UpdateThemeButton()
    {
        ThemeIcon.Symbol = ThemeService.IsDark ? SymbolRegular.WeatherSunny24 : SymbolRegular.WeatherMoon24;
        ThemeText.Text = ThemeService.IsDark ? "浅色" : "深色";
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // 鼠标已释放时忽略
        }
    }

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Max_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
