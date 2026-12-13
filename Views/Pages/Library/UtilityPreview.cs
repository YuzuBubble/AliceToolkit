using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Models.Samples;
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
                    ? Toggle(plugin.Enabled, value => { plugin.Enabled = value; context.Notify(value ? "样例插件已启用" : "样例插件已停用"); })
                    : Btn("添加样例", Icon.Add24, () => { plugin.Installed = true; Render(); context.Notify($"{plugin.Name} 已添加到预览"); }));
                if (plugin.HasUpdate)
                    actions.Children.Add(Btn("更新", Icon.ArrowClockwise24, () =>
                    {
                        plugin.Version = plugin.LatestVersion;
                        Render();
                        context.Notify("已更新样例插件版本");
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
            if (cards.Children.Count == 0) cards.Children.Add(Empty("没有符合当前筛选条件的样例插件"));
        }
        var pivot = new TabBar(0, "插件目录", "已添加");
        pivot.Changed += i => { tab = i; Render(); };
        var categories = new[] { filter }.Concat(SampleStore.Plugins.Select(x => x.Category).Distinct());
        var toolbar = new UIElement[] { Search("搜索插件", value => { query = value; Render(); }, 175),
            Combo(categories, 0, value => { filter = value; Render(); }),
            Btn("刷新", Icon.ArrowClockwise24, () => { Render(); context.Notify("插件目录样例已刷新"); }) };
        Render();
        return Shell("插件管理", "目录与启用状态 · 本地样例", toolbar, Scroll(VStack(10, pivot, cards)));
    }

    public static FrameworkElement PassportPage(PageContext context)
    {
        var state = SampleStore.Passport;
        var body = new ContentControl();
        void Render()
        {
            var button = state.SignedIn
                ? Btn("退出样例通行证", null, () => { state.SignedIn = false; Render(); })
                : Btn("体验通行证", Icon.Person24, () => { state.SignedIn = true; Render(); context.Notify("已载入样例通行证"); }, true);
            var devices = state.Devices.Select(device => (UIElement)SettingRow(Icon.Desktop24,
                device.Name, device.LastSeen, device.IsCurrent ? Chip("当前设备") : null)).ToArray();
            body.Content = VStack(10,
                Banner(128, VStack(8, WhiteText("爱丽丝通行证", 26, FontWeights.SemiBold), WhiteText("配置、收藏与养成计划", 13))),
                Section("通行证资料", VStack(8, KeyValues([("身份", state.SignedIn ? state.Nickname : "访客"),
                    ("通行证编号", state.SignedIn ? state.PassportId : "—"), ("最近同步", state.LastSync?.ToString("g") ?? "—")]), button)),
                Section("样例同步项目", VStack(4, state.Sync.Select(name => (UIElement)
                    SettingRow(Icon.ArrowClockwise24, name.Key, "本次预览偏好",
                        Toggle(name.Value, value => state.Sync[name.Key] = value))).ToArray()),
                    Btn("同步演示", Icon.ArrowClockwise24, () =>
                    {
                        if (!state.SignedIn) { context.Notify("请先载入样例通行证"); return; }
                        state.LastSync = DateTime.Now;
                        Render();
                        context.Notify("样例同步完成");
                    })),
                Section("设备列表", VStack(4, devices)));
        }
        Render();
        return Shell("通行证", "账号权益与同步 · 本地样例", [], Scroll(body));
    }

    public static FrameworkElement FeedbackPage(PageContext context)
    {
        var threads = new StackPanel();
        var detail = new ContentControl();
        var active = SampleStore.Feedback.FirstOrDefault();
        var draft = false;

        void Render()
        {
            threads.Children.Clear();
            foreach (var thread in SampleStore.Feedback)
            {
                threads.Children.Add(Selectable(VStack(5, Heading(thread.Title, 13), HStack(7, Chip(thread.Status), Muted(thread.Category))),
                    thread == active && !draft, () => { active = thread; draft = false; Render(); }));
            }
            if (draft)
            {
                var title = Input("标题");
                var description = Input("样例问题描述");
                description.MinHeight = 100;
                var category = "界面建议";
                detail.Content = Section("新建样例反馈", VStack(8, title,
                    Combo(["界面建议", "使用问题", "功能建议"], 0, value => category = value), description,
                    Btn("保存到预览", Icon.Save24, () =>
                    {
                        if (string.IsNullOrWhiteSpace(title.Text) || string.IsNullOrWhiteSpace(description.Text))
                        {
                            context.Notify("请输入标题和描述");
                            return;
                        }
                        active = new FeedbackThread { Id = Guid.NewGuid().ToString("N"), Title = title.Text.Trim(), Category = category, Created = DateTime.Now };
                        active.Messages.Add(new FeedbackMessage(true, "我", description.Text, DateTime.Now));
                        SampleStore.Feedback.Insert(0, active);
                        draft = false;
                        Render();
                    }, true)));
                return;
            }
            if (active is null)
            {
                detail.Content = Empty("选择反馈，或创建一项样例反馈");
                return;
            }
            var reply = Input("输入样例回复");
            detail.Content = Section(active.Title, VStack(9,
                HStack(8, Chip(active.Status), Muted(active.Created.ToString("g"))),
                VStack(6, active.Messages.Select(message => (UIElement)Inset(VStack(4, Muted($"{message.Author} · {message.Time:g}"),
                    Text(message.Text, wrap: true)))).ToArray()),
                reply, Btn("保存回复", Icon.Save24, () =>
                {
                    if (string.IsNullOrWhiteSpace(reply.Text)) return;
                    active.Messages.Add(new FeedbackMessage(true, "我", reply.Text.Trim(), DateTime.Now));
                    Render();
                })));
        }

        Render();
        return Shell("反馈", "会话与工单 · 本地样例",
            [Btn("新建反馈", Icon.Add24, () => { draft = true; Render(); }, true)],
            Scroll(Columns((Px(235), Card(VStack(8, Heading("反馈列表"), threads), 10)), (Px(9), new Border()), (Star(), detail))));
    }

}
