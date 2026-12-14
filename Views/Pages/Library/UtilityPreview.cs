using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Services;
using AliceToolkit.Services.Samples;
using AliceToolkit.Views.Pages.Progress;
using Icon = Wpf.Ui.Controls.SymbolRegular;
using static AliceToolkit.Views.Pages.Library.UiKit;

namespace AliceToolkit.Views.Pages.Library;

internal static class UtilityPreview
{
    public static FrameworkElement PluginsPage(PageContext context)
    {
        var cards = new StackPanel();
        var query = "";
        var filter = "全部分类";
        var tab = 0;

        void Render()
        {
            cards.Children.Clear();
            var plugins = SampleStore.Plugins.Where(plugin =>
                (filter == "全部分类" || plugin.Category == filter) &&
                (tab == 0 || plugin.Installed) &&
                $"{plugin.Name} {plugin.Summary}".Contains(query, StringComparison.OrdinalIgnoreCase));
            foreach (var plugin in plugins)
            {
                var name = HStack(8, Avatar(plugin.Name, PaletteColor(plugin.Category), 38),
                    VStack(3, Heading(plugin.Name, 15), Muted($"{plugin.Author} · {plugin.Category} · v{plugin.Version}")));
                var actions = HStack(8, plugin.Installed
                    ? Toggle(plugin.Enabled, value => { plugin.Enabled = value; context.Notify(value ? "插件已启用" : "插件已停用"); })
                    : Btn("添加", Icon.Add24, () => { plugin.Installed = true; Render(); context.Notify($"{plugin.Name} 已添加"); }));
                if (plugin.HasUpdate)
                    actions.Children.Add(Btn("更新", Icon.ArrowClockwise24, () =>
                    {
                        plugin.Version = plugin.LatestVersion;
                        Render();
                        context.Notify("已更新插件版本");
                    }));
                var details = new Expander
                {
                    Header = "查看说明与权限",
                    Content = VStack(6, Muted(plugin.Description, 12, true), Muted(string.Join(" · ", plugin.Permissions), 12, true))
                };
                cards.Children.Add(Card(VStack(8, Columns((Star(), name), (AutoLen, actions)),
                    Muted(plugin.Summary, 13, true), details)));
                cards.Children.Add(new Border { Height = 8 });
            }
            if (cards.Children.Count == 0) cards.Children.Add(Empty("没有符合当前筛选条件的插件"));
        }
        var pivot = new TabBar(0, "插件目录", "已添加");
        pivot.Changed += i => { tab = i; Render(); };
        var categories = new[] { filter }.Concat(SampleStore.Plugins.Select(x => x.Category).Distinct());
        var toolbar = new UIElement[] { Search("搜索插件", value => { query = value; Render(); }, 175),
            Combo(categories, 0, value => { filter = value; Render(); }),
            Btn("刷新", Icon.ArrowClockwise24, () => { Render(); context.Notify("插件目录已刷新"); }) };
        Render();
        return Shell("插件管理", "目录与启用状态", toolbar, Scroll(VStack(10, pivot, cards)));
    }

    public static FrameworkElement PassportPage(PageContext context)
    {
        var state = SampleStore.Passport;
        var body = new ContentControl();
        void Render()
        {
            var button = state.SignedIn
                ? Btn("退出通行证", null, () => { state.SignedIn = false; Render(); })
                : Btn("体验通行证", Icon.Person24, () => { state.SignedIn = true; Render(); context.Notify("已载入通行证"); }, true);
            var devices = state.Devices.Select(device => (UIElement)SettingRow(Icon.Desktop24,
                device.Name, device.LastSeen, device.IsCurrent ? Chip("当前设备") : null)).ToArray();
            body.Content = VStack(10,
                Banner(128, VStack(8, WhiteText("爱丽丝通行证", 26, FontWeights.SemiBold), WhiteText("配置、收藏与养成计划", 13))),
                Section("通行证资料", VStack(8, KeyValues([("身份", state.SignedIn ? state.Nickname : "访客"),
                    ("通行证编号", state.SignedIn ? state.PassportId : "—"), ("最近同步", state.LastSync?.ToString("g") ?? "—")]), button)),
                Section("同步项目", VStack(4, state.Sync.Select(name => (UIElement)
                    SettingRow(Icon.ArrowClockwise24, name.Key, "偏好",
                        Toggle(name.Value, value => state.Sync[name.Key] = value))).ToArray()),
                    Btn("同步", Icon.ArrowClockwise24, () =>
                    {
                        if (!state.SignedIn) { context.Notify("请先载入通行证"); return; }
                        state.LastSync = DateTime.Now;
                        Render();
                        context.Notify("同步完成");
                    })),
                Section("设备列表", VStack(4, devices)));
        }
        Render();
        return Shell("通行证", "账号权益与同步", [], Scroll(body));
    }

    public static FrameworkElement FeedbackPage(PageContext context)
    {
        var threads = new StackPanel();
        var status = Muted("", wrap: true);
        CancellationTokenSource? loading = null;
        var refresh = new Wpf.Ui.Controls.Button { Content = "刷新", Icon = new Wpf.Ui.Controls.SymbolIcon { Symbol = Icon.ArrowClockwise24 } };
        refresh.Click += async (_, _) => await RefreshAsync();

        async Task RefreshAsync()
        {
            loading?.Cancel();
            using var source = new CancellationTokenSource();
            loading = source;
            refresh.IsEnabled = false;
            status.Text = "正在读取 GitHub Issues…";
            try
            {
                var items = await GitHubIssueService.RecentAsync(source.Token);
                if (source.IsCancellationRequested) return;
                threads.Children.Clear();
                foreach (var issue in items)
                {
                    var row = Card(Columns(
                        (Px(78), Chip(issue.Closed ? "已关闭" : "进行中")),
                        (Star(), VStack(5, Text(issue.Title, 14, FontWeights.SemiBold, wrap: true),
                            Muted($"#{issue.Number} · {issue.Updated.LocalDateTime:yyyy-MM-dd HH:mm} · {issue.Comments} 条评论"))),
                        (AutoLen, Btn("查看与回复", null, () => Open(issue.Number)))));
                    row.Margin = new Thickness(0, 0, 0, 8);
                    threads.Children.Add(row);
                }
                status.Text = items.Count == 0 ? "近期没有反馈" : $"最近更新 · {items.Count} 条";
            }
            catch (Exception error)
            {
                if (!source.IsCancellationRequested)
                    status.Text = $"读取失败，可直接打开 GitHub 查看。{error.Message}";
            }
            finally
            {
                if (loading == source)
                {
                    loading = null;
                    refresh.IsEnabled = true;
                }
            }
        }

        void Open(int? number = null, bool create = false)
        {
            try { GitHubIssueService.Open(number, create); }
            catch (Exception error) { context.Notify($"无法打开浏览器。{error.Message}"); }
        }

        var page = Shell("反馈中心", "GitHub Issues",
            [refresh, Btn("全部议题", null, () => Open()), Btn("新建反馈", Icon.Add24, () => Open(create: true), true)],
            Scroll(VStack(12, Heading("YuzuBubble / AliceToolkit", 18), status, threads)));
        page.Loaded += async (_, _) => await RefreshAsync();
        page.Unloaded += (_, _) => loading?.Cancel();
        return page;
    }
}
