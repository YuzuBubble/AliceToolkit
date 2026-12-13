using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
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
        launch.SwapClientCommand.Execute(null);
        Check(configs.Value.GameExecutablePath == os && launch.ChannelStatus.Channel == GameChannel.International, launch.LaunchStatus);
        launch.SwapClientCommand.Execute(null);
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

        var history = new GachaHistoryStore(Path.Combine(folder, "gacha"));
        var pull = new GachaPull { Id = "001", GachaType = "2", ItemId = "1011", Time = "2026-01-01 00:00:00" };
        var old = new GachaAccount { Uid = "123", Timezone = 8, List = [pull, pull with { Id = "2" }] };
        await history.MergeAsync([old]);
        using var api = new GachaApiClient(new Fixture());
        using var community = new MiYouSheGachaClient(protector, new Fixture());
        var vm = new GachaViewModel(configs, new GachaCacheReader(), api, history, new UigfService(), settings, community);
        await vm.InitializeAsync();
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
