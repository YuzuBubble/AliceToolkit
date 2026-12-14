using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using AliceToolkit.Helpers;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Services.Channels;
using AliceToolkit.Services.Gacha;
using AliceToolkit.Services.Notes;
using AliceToolkit.ViewModels;
using AliceToolkit.Views.Pages;
using AliceToolkit.Views.Pages.Library;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "fixtures", Guid.NewGuid().ToString("N"))).FullName;
            CheckData(folder).GetAwaiter().GetResult();
            var app = new Application();
            app.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ThemesDictionary());
            app.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ControlsDictionary());
            foreach (var file in new[] { "Toolkit", "Shell" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"/AliceToolkit;component/Themes/{file}.xaml", UriKind.Relative) });
            ThemeService.Apply(false);
            CheckPresentation();
            CheckRegions(folder);
            var gallery = AgentGallery.Build([new(1011, "安比", "A", 60, 6, "电", "击破", "狡兔屋")]);
            foreach (var view in new[] { gallery }.Concat(new[] { "agentWiki", "engineWiki", "enemyWiki" }
                         .Select(route => LibraryPages.Create(route, _ => { }, _ => { }))))
            {
                foreach (var size in new[] { new Size(1120, 710), new Size(640, 640) })
                {
                    view.Measure(size);
                    view.Arrange(new Rect(size));
                    view.UpdateLayout();
                }
            }
            Console.WriteLine("PASS · 四个图鉴和角色视图的宽窄布局、双客户端切换");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void CheckPresentation()
    {
        var issues = GitHubIssueService.Parse("""
            [{"pull_request":{}},{"number":7,"title":"问题","state":"closed","updated_at":"2026-01-01T00:00:00Z","comments":2}]
            """u8.ToArray());
        Check(issues.Single() is { Number: 7, Closed: true, Comments: 2 }, "过滤拉取请求");
        Check(GitHubIssueService.Link(null, true) == "https://github.com/YuzuBubble/AliceToolkit/issues/new" &&
            GitHubIssueService.Link(7, false).EndsWith("/issues/7"), "反馈链接");
        foreach (var route in ProgressPages.Routes)
            ProgressPages.Create(route, _ => { }, _ => { }).Measure(new Size(900, 600));
        LibraryPages.Create("feedback", _ => { }, _ => { }).Measure(new Size(900, 600));

        ScrollBarBehavior.Install();
        var scroll = new ScrollViewer { Content = new Border { Height = 1600 }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var host = new Window
        {
            Content = scroll, Width = 340, Height = 200, ShowActivated = false,
            ShowInTaskbar = false, Opacity = 0, Top = -4000, Left = -4000
        };
        host.Show();
        try
        {
            host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            var bar = (ScrollBar)scroll.Template.FindName("PART_VerticalScrollBar", scroll);
            Check(SystemParameters.HighContrast || bar.Opacity == 0, "滚动条未隐藏");
            scroll.ScrollToVerticalOffset(250);
            scroll.UpdateLayout();
            Check(scroll.VerticalOffset > 0, "滚动失效");
        }
        finally { host.Close(); }
        Console.WriteLine("PASS · GitHub 议题、滚动与空状态");
    }

    private static void CheckRegions(string folder)
    {
        string Client(string biz)
        {
            var root = Directory.CreateDirectory(Path.Combine(folder, biz)).FullName;
            File.WriteAllText(Path.Combine(root, "config.ini"),
                $"[General]\ngame_version=1.0.0\ngame_biz={biz}\nchannel=1\nsub_channel=2\ncps=mihoyo\n");
            var path = Path.Combine(root, LauncherService.GameExecutableName);
            File.WriteAllText(path, "test");
            return path;
        }
        var cn = Client("nap_cn");
        var os = Client("nap_global");
        var configs = new Configs { Value = new() { GameExecutablePath = cn, AlternateGamePath = os } };
        var channels = new GameChannelService(new OfficialChannelCatalog(new HttpClient(new Fixture())),
            new RuntimeLogService(folder, TimeProvider.System), folder);
        var launch = new LaunchViewModel(configs, new OfflineLauncher(), channels, new ModService());
        var navigator = new PageNavigator();
        var settings = new NoteSettingsService(configs, new FakeProtector());
        using var client = new NoteApiClient(new FakeProtector(), TimeProvider.System, new Fixture());
        using var note = new NoteViewModel(settings, client, new DesktopNoteNotifier(), TimeProvider.System);
        using var community = new MiYouSheGachaClient(new FakeProtector(), new Fixture());
        using var api = new GachaApiClient(new Fixture());
        var pages = new FrameworkElement[]
        {
            new SettingsPage(new SettingsViewModel(launch, new LaunchSettingsService(configs),
                new SettingsTransferService(configs), note, new RuntimeLogService(folder, TimeProvider.System))),
            new LaunchPage(launch),
            new AgentsPage(new AgentsViewModel(settings, client), navigator),
            new GachaPage(new GachaViewModel(configs, new GachaCacheReader(), api,
                new GachaHistoryStore(folder), new UigfService(), settings, community), navigator),
            new NotePage(note, navigator)
        };
        foreach (var page in pages)
        {
            page.Measure(new Size(1080, 700));
            page.Arrange(new Rect(0, 0, 1080, 700));
        }
        var selector = (ComboBox)pages[1].FindName("ChannelPicker");
        Check(selector.Items.Count == 4, "服务器选择器");
        var alternate = launch.AlternateGamePath;
        launch.AlternateGamePath = "";
        launch.TargetChannel = GameChannel.International;
        launch.SwitchChannelCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(configs.Value.GameExecutablePath == cn && launch.ChannelOperation.Contains("客户端管理"), "缺少国际服目录保护");
        launch.AlternateGamePath = alternate;
        launch.SwitchChannelCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(configs.Value.GameExecutablePath == os && launch.ChannelStatus.Channel == GameChannel.International, launch.LaunchStatus);
        launch.TargetChannel = GameChannel.Official;
        launch.SwitchChannelCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(configs.Value.GameExecutablePath == cn, "切回国服");
        var original = File.ReadAllBytes(Path.Combine(folder, "nap_global", "config.ini"));
        try
        {
            channels.SwitchAsync(os, GameChannel.Official).GetAwaiter().GetResult();
            throw new Exception("国际服进入了 SDK 流程");
        }
        catch (InvalidDataException) { }
        Check(original.SequenceEqual(File.ReadAllBytes(Path.Combine(folder, "nap_global", "config.ini"))), "国际服文件变更");
    }

    private static async Task CheckData(string folder)
    {
        var configs = new Configs();
        var protector = new FakeProtector();
        var settings = new NoteSettingsService(configs, protector);
        var role = settings.SaveAccount(null, NoteRegion.Mainland, "123", "prod_gf_cn", "fake=sample");
        new AccountProfileService(configs).Save(null, NoteRegion.Mainland, "测试", "123");
        var transfer = new SettingsTransferService(configs);
        var path = Path.Combine(folder, "portable.json");
        await transfer.ExportAsync(path);
        var text = File.ReadAllText(path);
        Check(!text.Contains("fake") && !text.Contains("ProtectedCookie"), "敏感字段");
        Check(transfer.Import(path).Notes.Accounts.Single().ProtectedCookie == role.ProtectedCookie, "保留本机登录");
        Check(new SettingsTransferService(new Configs()).Import(path).Notes.Accounts.Single().ProtectedCookie == "", "跨机导入");
        var before = configs.Value;
        File.WriteAllText(path, text.Replace("123", "invalid"));
        try { transfer.Import(path); throw new Exception("无效数据被导入"); }
        catch (InvalidDataException) { }
        Check(configs.Value == before, "失败导入改动配置");

        using var notes = new NoteApiClient(protector, TimeProvider.System, new Fixture());
        var result = await notes.FetchAsync(role, new(), default);
        Check(result.Snapshot?.Energy == 122, "免签便笺");
        var blocked = await notes.FetchAsync(role with { Region = NoteRegion.Overseas }, new(), default);
        Check(blocked.Retcode == 1034 && blocked.Message == "verify", "上游错误");
        var agents = await notes.FetchAgentsAsync(role, new(), default);
        Check(agents.Single() is { Name: "安比", Level: 60, Rank: 2 }, "代理人映射");

        using var limited = new NoteApiClient(protector, TimeProvider.System, new RestrictedFixture());
        var limitedNote = await limited.FetchAsync(role, new(), default);
        Check(limitedNote.Retcode == 10041 && limitedNote.Message == "restricted", "保留战绩原始错误");
        var agentsVm = new AgentsViewModel(settings, limited);
        agentsVm.Reload();
        await agentsVm.SyncCommand.ExecuteAsync(null);
        Check(agentsVm.Status.Contains("10041") && agentsVm.Status.Contains("官方战绩验证"), "代理人风控提示");

        var history = new GachaHistoryStore(Path.Combine(folder, "gacha"));
        var pull = new GachaPull { Id = "001", GachaType = "2", ItemId = "1011", Time = "2026-01-01 00:00:00" };
        var old = new GachaAccount { Uid = "123", Timezone = 8, List = [pull, pull with { Id = "2" }] };
        await history.MergeAsync([old]);
        using var api = new GachaApiClient(new Fixture());
        using var community = new MiYouSheGachaClient(protector, new Fixture());
        var vm = new GachaViewModel(configs, new GachaCacheReader(), api, history, new UigfService(), settings, community);
        await vm.InitializeAsync();
        var cacheRoot = Directory.CreateDirectory(Path.Combine(folder, "ZenlessZoneZero_Data", "webCaches", "1", "Cache", "Cache_Data"));
        const string baseUrl = "https://webstatic.mihoyo.com/nap/event/e20230424gacha/index.html?authkey=a%2Bb%2Fc%3D&timestamp=";
        var dataPath = Path.Combine(cacheRoot.FullName, "data_2");
        await File.WriteAllTextAsync(dataPath, new string(' ', 65515) + baseUrl +
            "1796164542&gacha_type=2&real_gacha_type=3&page=99#/log" + "\0" + baseUrl + "1796164541000#/log");
        var gamePath = Path.Combine(folder, "ZenlessZoneZero.exe");
        using var locked = File.Open(dataPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var cache = new GachaCacheReader();
        var parsed = GachaLogLink.Parse(await cache.ReadLatestLinkAsync(gamePath, default));
        var query = parsed.MakePageUri("102", 1, "0").Query;
        Check(parsed.Timestamp == 1796164542 && query.Contains("authkey=a%2Bb%2Fc%3D") &&
            query.Contains("real_gacha_type=102") && !query.Contains("page=99"), "跨块缓存及分页");
        configs.Value = configs.Value with { GameExecutablePath = gamePath };
        using var rejectedApi = new GachaApiClient(new RestrictedFixture());
        var failed = new GachaViewModel(configs, cache, rejectedApi, history, new UigfService(), settings, community);
        await failed.SyncCommand.ExecuteAsync(null);
        Check(failed.Status.Contains("链接时间") && failed.Status.Contains("retcode -1") &&
            failed.Status.Contains("同步米游社逐抽") && !failed.Status.Contains("authkey") &&
            (await history.LoadAsync("123"))?.List.Count == 2, "缓存失败保护和提示");
        Console.WriteLine("PASS · 10041 提示、缓存时间及转义、-1 提示与档案保护");
        await vm.SyncMiYouSheCommand.ExecuteAsync(null);
        Check(vm.Summaries.Sum(s => s.TotalPulls) == 3 && vm.Status.Contains("新增 1"), vm.Status);
        var updated = (await history.LoadAsync("123"))!;
        Check(updated.List.First().Name == "安比" && updated.List.First().Time == pull.Time, "旧记录补全");
        var again = await history.MergeAsync([updated, old with { Uid = "456" }]);
        Check(again.AddedCount == 2 && history.ListUids().Count == 2, "重复导入与 UID 隔离");
        var conflict = await history.MergeAsync([old with { List = [pull with { ItemId = "9" }, pull with { Id = "4" }] }]);
        Check(conflict is { AddedCount: 1, Conflicts: 1 }, "冲突不阻塞新增");
        Console.WriteLine("PASS · 设置账号迁移、无凭证导出、错误回滚、便笺、代理人、六池同步、调频合并");
    }

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
    }

    private sealed class Configs : IConfigService
    {
        public AppConfig Value { get; set; } = new();
        public AppConfig Load() => Value;
        public void Save(AppConfig config) => Value = config;
    }

    private sealed class OfflineLauncher : ILauncherService
    {
        public LaunchPaths DetectPaths(LaunchPaths current) => current;
        public LaunchCommand BuildCommand(AppConfig config) => new LauncherService().BuildCommand(config);
        public string FormatCommand(LaunchCommand command) => command.Executable;
        public System.Diagnostics.Process Start(LaunchCommand command) => throw new Exception("禁止启动游戏");
        public bool IsGameRunning() => false;
    }

    private sealed class FakeProtector : INoteCookieProtector
    {
        public string Protect(string cookie) => cookie;
        public string Unprotect(string ciphertext) => ciphertext;
    }

    private sealed class RestrictedFixture : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var json = request.RequestUri!.AbsolutePath.EndsWith("getGachaLog")
                ? """{"retcode":-1,"message":"authkey=redacted"}"""
                : """{"retcode":10041,"message":"restricted"}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }

    private sealed class Fixture : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Check(!request.Headers.Contains("DS") && request.Headers.Contains("x-rpc-app_version"), "战绩默认参数");
            var uri = request.RequestUri!;
            var json = uri.AbsolutePath switch
            {
                "/event/game_record_zzz/api/zzz/avatar/basic" =>
                    """{"retcode":0,"data":{"avatar_list":[{"id":1011,"level":60,"rank":2,"name_mi18n":"安比"}]}}""",
                "/event/game_record_zzz/api/zzz/note" when uri.Host.EndsWith("hoyolab.com") =>
                    """{"retcode":1034,"message":"verify"}""",
                "/event/game_record_zzz/api/zzz/note" => """{"retcode":0,"data":{"energy":{"progress":{"current":122}}}}""",
                "/event/game_record_zzz/api/zzz/gacha_record" when uri.Query.EndsWith("gacha_type=2") =>
                    """
                    {"retcode":0,"data":{"has_more":false,"gacha_item_list":[
                    {"id":"3","item_id":1011,"item_name":"安比","rarity":"A","date":{"year":2026,"month":1,"day":1,"hour":1,"minute":0,"second":0}},
                    {"id":1,"item_id":1011,"item_name":"安比","rarity":"A","date":{"year":2026,"month":1,"day":1,"hour":1,"minute":0,"second":0}}]}}
                    """,
                "/event/game_record_zzz/api/zzz/gacha_record" => """{"retcode":0,"data":{"gacha_item_list":[]}}""",
                _ => throw new Exception("意外的网络请求")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}
