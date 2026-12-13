using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.ViewModels;
using AliceToolkit.Views.Controls;

namespace AliceToolkit.Views.Pages;

public partial class DashboardPage : Page
{
    public static readonly DependencyProperty AnnColumnsProperty =
        DependencyProperty.Register(nameof(AnnColumns), typeof(int), typeof(DashboardPage), new PropertyMetadata(3));

    private static readonly string[] WeekNames = ["星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六"];
    private static readonly string[] WeekShort = ["日", "一", "二", "三", "四", "五", "六"];
    private readonly DashboardViewModel _viewModel;
    private readonly PageNavigator _navigator;
    private readonly List<Announcement> _events;
    private readonly List<Announcement> _notices;
    private Announcement? _detail;
    private string _pool = "2";

    public int AnnColumns
    {
        get => (int)GetValue(AnnColumnsProperty);
        set => SetValue(AnnColumnsProperty, value);
    }

    public DashboardPage(DashboardViewModel viewModel, PageNavigator navigator)
    {
        _viewModel = viewModel;
        _navigator = navigator;
        _events = BuildAnnouncements(true);
        _notices = BuildAnnouncements(false);
        InitializeComponent();
        DataContext = viewModel;
        PoolExclusive.IsChecked = true;
        TabEvent.IsChecked = true;
        AchMedalIcon.Content = GameArt.Tile("调查协会纪念币", 36);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.Notes.PropertyChanged += NotesChanged;
        _viewModel.Launch.PropertyChanged += LaunchChanged;
        _viewModel.PropertyChanged += DashboardChanged;
        _viewModel.Notes.Initialize();
        RenderHeader();
        WeekGrid.Children.Clear();
        BuildCalendar();
        RenderNotes();
        RenderGacha();
        RenderLaunch();
        await Task.WhenAll(_viewModel.RefreshAsync(), _viewModel.LocalAccounts.InitializeAsync(),
            _viewModel.Launch.InitializeAsync(), _viewModel.RefreshGameStatusAsync());
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _viewModel.Notes.PropertyChanged -= NotesChanged;
        _viewModel.Launch.PropertyChanged -= LaunchChanged;
        _viewModel.PropertyChanged -= DashboardChanged;
    }

    private void NotesChanged(object? sender, PropertyChangedEventArgs e) => RenderNotes();

    private void LaunchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LaunchViewModel.ChannelStatus) or nameof(LaunchViewModel.Mode)) RenderLaunch();
    }

    private void DashboardChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DashboardViewModel.GachaPools) or nameof(DashboardViewModel.GachaStatus)) RenderGacha();
        if (e.PropertyName is nameof(DashboardViewModel.GameStatus) or nameof(DashboardViewModel.GameRunning)) RenderLaunch();
    }

    private void RenderHeader()
    {
        var now = DateTime.Now;
        var hour = now.Hour;
        var greet = hour < 6 ? "夜深了" : hour < 11 ? "早上好" : hour < 14 ? "中午好" : hour < 18 ? "下午好" : "晚上好";
        GreetingText.Text = $"{greet}，绳匠";
        DateText.Text = string.IsNullOrEmpty(GameMediaCatalog.CapturedOn)
            ? $"{now:M月d日} {WeekNames[(int)now.DayOfWeek]}"
            : $"{now:M月d日} {WeekNames[(int)now.DayOfWeek]} · 公告快照 {GameMediaCatalog.CapturedOn}";
    }

    private async void RefreshAll_Click(object sender, RoutedEventArgs e)
    {
        RenderHeader();
        WeekGrid.Children.Clear();
        BuildCalendar();

        await Task.WhenAll(_viewModel.RefreshAsync(), _viewModel.LocalAccounts.InitializeAsync(),
            _viewModel.RefreshGameStatusAsync());
    }

    private void Go_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string route })
        {
            _navigator.Navigate(route);
        }
    }

    private void ToggleLocalProfiles_Click(object sender, RoutedEventArgs e)
    {
        LocalProfiles.IsExpanded = !LocalProfiles.IsExpanded;
        if (LocalProfiles.IsExpanded) LocalProfiles.BringIntoView();
    }

    private void RenderLaunch()
    {
        var launch = _viewModel.Launch;
        var channel = launch.ChannelStatus.Channel is { } detected ? GameChannelStatus.DisplayName(detected) : "待识别渠道";
        LaunchServerText.Text = $"{channel} · {(launch.Mode == GameLaunchMode.Official ? "纯净启动" : "视觉补丁")}";
        LaunchStateText.Text = _viewModel.GameStatus;
        if (_viewModel.GameRunning) LaunchDot.SetResourceReference(Shape.FillProperty, "SuccessBrush");
        else LaunchDot.Fill = Brushes.LightSlateGray;
    }

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.Launch.StartGameCommand.CanExecute(null))
        {
            return;
        }

        await _viewModel.Launch.StartGameCommand.ExecuteAsync(null);
        await _viewModel.RefreshGameStatusAsync();
    }

    private void Pool_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string pool })
        {
            _pool = pool;
            RenderGacha();
        }
    }

    private void RenderGacha()
    {
        var pool = _viewModel.GachaPools.FirstOrDefault(summary => summary.Pool.Code == _pool);
        var definition = GachaPool.All.First(item => item.Code == _pool);
        GachaSText.Text = pool?.PityDisplay ?? "—";
        GachaSSub.Text = $"/ {definition.PityLimit} 抽";
        GachaAText.Text = pool is { TotalPulls: > 0 } ? $"{pool.ACount:N0}" : "—";
        GachaBar.Maximum = definition.PityLimit;
        GachaBar.Value = pool?.PityProgress ?? 0;
        var last = pool?.Sightings.FirstOrDefault();
        GachaLastText.Text = pool is { TotalPulls: > 0 } ? $"累计 {pool.TotalPulls:N0} 抽" : _viewModel.GachaStatus;
        GachaLastIcon.Content = last is null ? null : GameArt.Tile(last.ItemName, 23);
        GachaLastPull.Text = last is null ? "" : $"{last.PullsDisplay} 抽";
    }

    private async void RefreshNotes_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.Notes.HasSelection)
        {
            _navigator.Navigate(typeof(AccountPage));
            return;
        }

        if (_viewModel.Notes.CanRefresh)
        {
            await _viewModel.Notes.RefreshCommand.ExecuteAsync(null);
        }
    }

    private void RenderNotes()
    {
        var notes = _viewModel.Notes;
        NotesUpdatedText.Text = notes.DataSource;
        NotesUpdatedText.ToolTip = notes.Status;
        NoteTiles.ItemsSource = new NoteTile[]
        {
            new("电量", notes.EnergyDisplay, notes.Countdown),
            new("每日活跃", notes.DailyActivity, ""),
            new("录像店", notes.VideoStore, ""),
            new("刮刮卡", notes.ScratchCard, "")
        };
    }


    private void BuildCalendar()
    {
        var today = DateTime.Today;
        MonthText.Text = today.ToString("yyyy年M月");
        var offset = ((int)today.DayOfWeek + 6) % 7;
        var monday = today.AddDays(-offset);

        for (var i = 0; i < 7; i++)
        {
            var day = monday.AddDays(i);
            var panel = new StackPanel();
            panel.Children.Add(CreateDayText(WeekShort[(int)day.DayOfWeek], 10, 0.7));
            panel.Children.Add(CreateDayText(day.Day.ToString(), 12.5, 1, FontWeights.SemiBold));

            var marker = new Ellipse
            {
                Width = 4,
                Height = 4,
                Margin = new Thickness(0, 2, 0, 0),
                Visibility = day == today ? Visibility.Visible : Visibility.Hidden
            };
            marker.SetBinding(Shape.FillProperty, AncestorForeground());
            panel.Children.Add(marker);

            var rb = new RadioButton
            {
                Style = (Style)FindResource("DayStyle"),
                GroupName = "HomeCalDay",
                Content = panel,
                Tag = day,
                ToolTip = day.ToString("M月d日")
            };
            rb.Checked += (_, _) => RenderDay(day);
            WeekGrid.Children.Add(rb);
            if (day == today)
            {
                rb.IsChecked = true;
            }
        }
    }

    private static TextBlock CreateDayText(string text, double size, double opacity, FontWeight? weight = null)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            Opacity = opacity,
            HorizontalAlignment = HorizontalAlignment.Center,
            FontWeight = weight ?? FontWeights.Normal
        };
        tb.SetBinding(TextBlock.ForegroundProperty, AncestorForeground());
        return tb;
    }

    private static Binding AncestorForeground() => new("Foreground")
    {
        RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(RadioButton), 1)
    };

    private void RenderDay(DateTime day)
    {
        var events = _events.Where(ann => ann.StartsAt.Date <= day.Date && ann.EndsAt.Date >= day.Date)
            .Take(3)
            .Select(ann => new CalEvent(ann.Title, ann.StartsAt.Date == day.Date ? ann.StartsAt.ToString("HH:mm") : "进行中",
                (Brush)FindResource("AccentBrush"), ann))
            .ToArray();
        CalEventList.ItemsSource = events;
    }


    private void AnnTab_Checked(object sender, RoutedEventArgs e)
    {
        if (_events is null)
        {
            return;
        }

        AnnList.ItemsSource = CurrentAnns;
        UpdateAnnCount();
    }

    private List<Announcement> CurrentAnns => TabNotice.IsChecked == true ? _notices : _events;

    private void UpdateAnnCount()
    {
        var list = CurrentAnns;
        AnnCountText.Text = list.Count == 0 ? "暂无本地公告" : $"共 {list.Count} 条 · {list.Count(a => a.IsUnread)} 条未读";
    }

    private void MarkAllRead_Click(object sender, RoutedEventArgs e)
    {
        foreach (var a in CurrentAnns)
        {
            a.IsRead = true;
        }

        UpdateAnnCount();
        if (Window.GetWindow(this) is MainWindow window) window.Notify("当前页签的公告已全部标为已读");
    }

    private void Ann_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Announcement a })
        {
            OpenDetail(a);
        }
    }

    private void OpenDetail(Announcement a)
    {
        _detail = a;
        a.IsRead = true;
        UpdateAnnCount();

        DetailCover.Background = a.Cover;
        DetailTitle.Text = a.Title;
        DetailTime.Text = a.ShowProgress ? $"{a.Tag} · {a.TimeText} · {a.RemainText}" : $"{a.Tag} · {a.TimeText}";
        DetailBody.Text = a.Body;
        DetailGoButton.Content = "打开国服公告";
        DetailReadButton.Content = "标为未读";

        DetailOverlay.Visibility = Visibility.Visible;
        DetailOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
    }

    private void CloseDetail()
    {
        DetailOverlay.Visibility = Visibility.Collapsed;
        _detail = null;
    }

    private void CloseDetail_Click(object sender, RoutedEventArgs e) => CloseDetail();

    private void Overlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => CloseDetail();

    private void DetailCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

    private void ToggleRead_Click(object sender, RoutedEventArgs e)
    {
        if (_detail is null)
        {
            return;
        }

        _detail.IsRead = !_detail.IsRead;
        DetailReadButton.Content = _detail.IsRead ? "标为未读" : "标为已读";
        UpdateAnnCount();
    }

    private void DetailGo_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(OfficialAnnouncementsUrl) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            if (Window.GetWindow(this) is MainWindow window) window.Notify("无法打开默认浏览器");
        }
    }

    private void Page_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DetailOverlay.Visibility == Visibility.Visible)
        {
            CloseDetail();
            e.Handled = true;
        }
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e) =>
        AnnColumns = e.NewSize.Width >= 1280 ? 4 : 3;

    private const string OfficialAnnouncementsUrl =
        "https://sdk.mihoyo.com/nap/announcement/index.html?bundle_id=nap_cn&game=nap&game_biz=nap_cn&lang=zh-cn&level=60&platform=pc&region=prod_gf_cn&uid=1#/";

    private static List<Announcement> BuildAnnouncements(bool activity)
    {
        var now = DateTimeOffset.Now;
        return GameMediaCatalog.Announcements.Where(entry => entry.IsActivity == activity).Select(entry =>
        {
            Brush cover = Brushes.SlateGray;
            if (GameMediaCatalog.Bitmap(entry.File) is { } image)
            {
                var art = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
                art.Freeze();
                cover = art;
            }

            var duration = (entry.EndsAt - entry.StartsAt).TotalSeconds;
            var remaining = entry.EndsAt - now;
            var progress = duration > 0 ? Math.Clamp((now - entry.StartsAt).TotalSeconds / duration * 100, 0, 100) : 0;
            var time = now < entry.StartsAt ? "未开始"
                : remaining <= TimeSpan.Zero ? "已结束"
                : remaining.TotalDays >= 1 ? $"剩余 {(int)remaining.TotalDays} 天"
                : $"剩余 {Math.Max(1, (int)remaining.TotalHours)} 小时";

            return new Announcement
            {
                Tag = entry.Tag,
                StartsAt = entry.StartsAt,
                EndsAt = entry.EndsAt,
                Title = entry.Title,
                Body = $"绝区零国服官方公告 · 本地快照 {GameMediaCatalog.CapturedOn}\n时间以北京时间为准。打开国服公告可查看详情。\n\n© miHoYo",
                Cover = cover,
                TimeText = activity
                    ? $"{entry.StartsAt:MM/dd HH:mm} – {entry.EndsAt:MM/dd HH:mm}"
                    : $"发布于 {entry.StartsAt:MM/dd HH:mm}",
                Progress = progress,
                RemainText = time,
                ShowProgress = activity
            };
        }).ToList();
    }

    public sealed record NoteTile(string Label, string Value, string Sub);
    public sealed record CalEvent(string Title, string Time, Brush Dot, Announcement Announcement);

    public sealed class Announcement : INotifyPropertyChanged
    {
        private bool _isRead;
        public DateTimeOffset StartsAt { get; init; }
        public DateTimeOffset EndsAt { get; init; }

        public string Tag { get; init; } = "";
        public string Title { get; init; } = "";
        public string Body { get; init; } = "";
        public Brush Cover { get; init; } = Brushes.SlateGray;
        public string TimeText { get; init; } = "";
        public double Progress { get; init; }
        public string RemainText { get; init; } = "";
        public bool ShowProgress { get; init; }

        public bool IsRead
        {
            get => _isRead;
            set
            {
                if (_isRead == value)
                {
                    return;
                }

                _isRead = value;
                OnChanged();
                OnChanged(nameof(IsUnread));
            }
        }

        public bool IsUnread => !_isRead;

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
