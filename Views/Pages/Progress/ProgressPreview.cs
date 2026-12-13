using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using AliceToolkit.Models.Samples;
using AliceToolkit.Services.Samples;
using AliceToolkit.Views.Controls;
using Icon = Wpf.Ui.Controls.SymbolRegular;

namespace AliceToolkit.Views.Pages.Progress;

internal static class ProgressPreview
{
    private sealed record Achievement(string Name, string Category, string Detail, int Film, bool Initial);
    private sealed record Disc(string Set, int Slot, string Rank, string Main, string Subs);
    private static readonly Achievement[] Achievements =
    [
        new("初入新艾利都", "绳匠之路", "完成首次街区委托", 5, true),
        new("街角的熟面孔", "绳匠之路", "拜访六分街的店家", 10, true),
        new("不虚此行", "零号空洞", "完成一次高风险探索", 10, false),
        new("火力全开", "战斗技艺", "在挑战中连续触发连携技", 5, true),
        new("录像店值班", "绳匠之路", "完成三次录像店经营", 5, false),
        new("节拍行家", "战斗技艺", "使用三种属性完成挑战", 10, false),
        new("探索档案员", "零号空洞", "收录不同种类的鸣徽", 20, false),
        new("整装待发", "战斗技艺", "为代理人穿戴完整驱动盘套装", 5, true)
    ];
    private static readonly HashSet<string> Complete = Achievements.Where(x => x.Initial).Select(x => x.Name).ToHashSet();
    private static readonly Disc[] Discs =
    [
        new("激素朋克", 1, "S", "生命值", "暴击率 +2.4% · 暴击伤害 +9.6%"),
        new("獠牙重金属", 2, "S", "攻击力", "异常精通 +18 · 攻击力 +3%"),
        new("混沌爵士", 4, "S", "暴击率", "穿透值 +9 · 攻击力 +6%"),
        new("极地重金属", 5, "S", "冰属性伤害", "暴击率 +7.2% · 暴击伤害 +4.8%"),
        new("震星迪斯科", 6, "A", "冲击力", "防御力 +9 · 攻击力 +3%"),
        new("自由蓝调", 3, "A", "防御力", "异常精通 +9 · 生命值 +3%")
    ];
    private static readonly Dictionary<Disc, string> Equipped = new();
    private static readonly HashSet<string> PreparedMaterials = new();

    public static FrameworkElement AchievementPage(PageContext context)
    {
        var body = new StackPanel();
        var progress = Kit.Muted("");
        var query = "";
        var group = 0;
        var category = 0;
        var categories = new[] { "全部", "绳匠之路", "战斗技艺", "零号空洞" };

        void Render()
        {
            body.Children.Clear();
            progress.Text = $"{Complete.Count} / {Achievements.Length} 项样例已完成";
            body.Children.Add(Kit.Header(["*", "120", "80", "80"], "达成条件", "分类", "奖励", "完成"));
            foreach (var achievement in Achievements.Where(item =>
                         $"{item.Name} {item.Detail}".Contains(query, StringComparison.OrdinalIgnoreCase) &&
                         (category == 0 || item.Category == categories[category]) &&
                         (group == 0 || Complete.Contains(item.Name) == (group == 1))))
            {
                var check = Kit.Check("", Complete.Contains(achievement.Name), value =>
                {
                    if (value) Complete.Add(achievement.Name);
                    else Complete.Remove(achievement.Name);
                    Kit.Later(Render);
                });
                var row = Kit.Cols("*", "120", "80", "80")
                    .Put(Kit.V(Kit.Title(achievement.Name), Kit.Muted(achievement.Detail)), 0, 0)
                    .Put(Kit.Muted(achievement.Category), 0, 1)
                    .Put(Kit.H(GameArt.Tile("菲林", 20), Kit.Colored(achievement.Film.ToString(), Kit.Gold).M(4, 0, 0, 0)), 0, 2)
                    .Put(check, 0, 3);
                body.Children.Add(Kit.Card(row, 10).M(0, 4, 0, 0));
            }
            if (body.Children.Count == 1) body.Children.Add(Kit.Empty("没有符合条件的成就"));
        }

        var tabs = new TabBar(0, "全部成就", "已完成", "未完成").On(index => { group = index; Render(); });
        var menu = Kit.V(Kit.Title("分类").M(0, 0, 0, 10), progress.M(0, 0, 0, 8));
        for (var i = 0; i < categories.Length; i++)
        {
            var index = i;
            menu.Children.Add(Kit.Btn(categories[i], () => { category = index; Render(); }).M(0, 0, 0, 5));
        }
        var search = Kit.Search("搜索成就名称", value => { query = value; Render(); });
        Render();
        var layout = Kit.Cols("182", "10", "*").Put(Kit.Card(menu), 0, 0).Put(Kit.Scroll(body), 0, 2);
        return Kit.Shell("成就管理", "本地成就样例", Kit.H(search,
            Kit.Btn("导入样例", () => { Complete.Add(Achievements[2].Name); Render(); context.Notify("已导入一项样例成就"); }, Icon.ArrowDownload24).M(6, 0, 0, 0)), tabs, layout);
    }

    public static FrameworkElement AgentPage(PageContext context)
    {
        var tiles = new WrapPanel();
        var detail = new ContentControl();
        var agents = SampleStore.Agents.Where(agent => agent.Rank == "S").Take(10).ToArray();
        var tab = new TabBar(0, "基础信息", "装备", "影画");
        var selected = agents[0];

        void Select(AgentInfo agent)
        {
            selected = agent;
            var content = tab.Selected switch
            {
                1 => Kit.V(Kit.Title("已装备驱动盘").M(0, 0, 0, 10),
                    Kit.V(Equipped.Where(pair => pair.Value == agent.Name).Select(pair =>
                        (UIElement)Kit.H(GameArt.Tile(pair.Key.Set, 32), Kit.Muted($"位置 {pair.Key.Slot}").M(6, 0, 0, 0)))
                        .DefaultIfEmpty(Kit.Muted("尚无样例装备")).ToArray()),
                    Kit.Btn("打开背包", () => context.Navigate("inventory")).M(0, 10, 0, 0)),
                2 => Kit.V(Kit.Title("意象影画").M(0, 0, 0, 10),
                    Kit.V(agent.Mindscapes.Select((entry, index) =>
                    {
                        var states = SampleStore.Mindscapes(agent.Id);
                        return (UIElement)Kit.Check($"{index + 1}  {entry.Title}", states[index], value => states[index] = value).M(0, 0, 0, 7);
                    }).ToArray())),
                _ => Kit.V(Kit.KV("阵营", agent.Faction), Kit.KV("属性 / 特性", $"{agent.Attribute} / {agent.Specialty}"),
                    Kit.KV("攻击力", agent.AtkMax.ToString("N0")), Kit.KV("生命值", agent.HpMax.ToString("N0")),
                    Kit.Btn("查看资料", () => { SampleStore.SetPending("agentWiki", agent.Id); context.Navigate("agentWiki"); }).M(0, 12, 0, 0))
            };
            detail.Content = Kit.Card(Kit.V(Kit.H(GameArt.Tile(agent.Name, 72), Kit.RankBadge(agent.Rank[0]).M(8, 8, 0, 0)), Kit.Divider(), content,
                Kit.Btn("加入养成计划", () =>
                {
                    SampleStore.AddToPlan(agent.Name);
                    context.Notify("已加入养成计划");
                    context.Navigate("cultivation");
                }, Icon.Add24, true).M(0, 15, 0, 0)));
        }

        void Filter(string query)
        {
            tiles.Children.Clear();
            foreach (var agent in agents.Where(item => $"{item.Name} {item.Attribute}".Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                var tile = Kit.Card(Kit.V(GameArt.Tile(agent.Name, 66), Kit.Muted(agent.Attribute + " · " + agent.Specialty)), 10).M(0, 0, 8, 8);
                tile.Width = 108;
                tiles.Children.Add(Kit.Row(tile, selected == agent, () => { Select(agent); Filter(query); }));
            }
        }

        tab.Changed += _ => Select(selected);
        Select(selected);
        Filter("");
        return Kit.Shell("我的代理人", $"{agents.Length} 位样例代理人", Kit.Search("搜索名称或属性", Filter), tab,
            Kit.Cols("*", "10", "286").Put(Kit.Scroll(tiles), 0, 0).Put(Kit.Scroll(detail), 0, 2));
    }

    public static FrameworkElement InventoryPage(PageContext context)
    {
        var list = new StackPanel();
        var detail = new ContentControl();
        var selected = Discs[0];
        var rank = 0;
        var query = "";
        var owner = SampleStore.Agents[0].Name;

        void Render()
        {
            list.Children.Clear();
            list.Children.Add(Kit.Header(["*", "85", "80", "108"], "套装", "位置", "评级", "装备状态"));
            foreach (var disc in Discs.Where(item => (rank == 0 || item.Rank == (rank == 1 ? "S" : "A")) &&
                         $"{item.Set} {item.Main}".Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                var row = Kit.Cols("*", "85", "80", "108").Put(GameArt.Tile(disc.Set, 39), 0, 0)
                    .Put(Kit.Muted(disc.Slot.ToString()), 0, 1).Put(Kit.RankBadge(disc.Rank[0]), 0, 2)
                    .Put(Equipped.TryGetValue(disc, out var equipped) ? GameArt.Tile(equipped, 34) : Kit.Muted("未装备"), 0, 3);
                list.Children.Add(Kit.Row(row, disc == selected, () => { selected = disc; Render(); }));
            }
            detail.Content = Kit.Card(Kit.V(
                Kit.H(GameArt.Tile(selected.Set, 64), Kit.RankBadge(selected.Rank[0]).M(8, 0, 0, 0)),
                Kit.Divider(), Kit.KV("套装位置", selected.Slot.ToString()), Kit.KV("主词条", selected.Main),
                Kit.Para(selected.Subs).M(0, 8, 0, 12),
                GameArt.Select(SampleStore.Agents.Select(agent => agent.Name), owner, "选择装备代理人", name => owner = name),
                Kit.Btn("装备到样例代理人", () =>
                {
                    foreach (var disc in Equipped.Where(pair => pair.Value == owner && pair.Key.Slot == selected.Slot).Select(pair => pair.Key).ToArray())
                        Equipped.Remove(disc);
                    Equipped[selected] = owner;
                    Render();
                    context.Notify("已装备到所选代理人");
                }, Icon.Add24, true).M(0, 10, 0, 0),
                Kit.Btn("查看我的代理人", () => context.Navigate("agents")).M(0, 6, 0, 0)));
        }
        Render();
        return Kit.Shell("背包与驱动盘", $"{Discs.Length} 件样例装备", Kit.Search("搜索套装或词条", value => { query = value; Render(); }),
            new TabBar(0, "全部驱动盘", "S 级", "A 级").On(index => { rank = index; Render(); }),
            Kit.Cols("*", "10", "276").Put(Kit.Card(Kit.Scroll(list)), 0, 0).Put(detail, 0, 2));
    }

    public static FrameworkElement CultivationPage(PageContext context)
    {
        var list = new StackPanel();
        var candidate = SampleStore.Agents[0].Name;
        void Render()
        {
            list.Children.Clear();
            if (SampleStore.CultivationPlan.Count == 0)
            {
                list.Children.Add(Kit.Card(Kit.Empty("还没有养成计划，从上方添加样例代理人")));
            }
            foreach (var name in SampleStore.CultivationPlan)
            {
                var agent = SampleStore.FindAgent(name)!;
                var chip = agent.Attribute switch
                {
                    "冰" => "基础冰结芯片",
                    "火" => "基础引燃芯片",
                    "电" => "基础电击芯片",
                    "以太" => "基础以太芯片",
                    _ => "基础物理芯片"
                };
                var badge = agent.Specialty == "异常" ? "初阶异常认证章" : "初阶强攻认证章";
                var items = new[] { ("资深调查员记录", "285"), (badge, "60"), ("丁尼", "800,000"), (chip, "86") };
                var materials = Kit.V(items.Select(item =>
                {
                    var key = name + item.Item1;
                    var check = Kit.Check("", PreparedMaterials.Contains(key), value =>
                    {
                        if (value) PreparedMaterials.Add(key);
                        else PreparedMaterials.Remove(key);
                    }).M(0, 0, 0, 6);
                    check.Content = Kit.H(GameArt.Tile(item.Item1, 29), Kit.Muted($"×{item.Item2}").M(5, 0, 0, 0));
                    AutomationProperties.SetName(check, $"{item.Item1} ×{item.Item2}");
                    return (UIElement)check;
                }).ToArray());
                list.Children.Add(Kit.Card(Kit.V(Kit.Section("代理人计划", Kit.Btn("移除", () => { SampleStore.CultivationPlan.Remove(name); Render(); })),
                    Kit.Divider(), Kit.H(GameArt.Tile(name, 62), Kit.V(Kit.KV("目标等级", "60"), Kit.KV("目标技能", "11 / 12")).M(10, 0, 0, 0)),
                    Kit.Divider(), Kit.Title("材料清单").M(0, 0, 0, 8), materials)).M(0, 0, 0, 8));
            }
        }
        var commands = Kit.H(GameArt.Select(SampleStore.Agents.Select(agent => agent.Name), candidate, "选择养成代理人", name => candidate = name),
            Kit.Btn("添加到计划", () => { if (SampleStore.AddToPlan(candidate)) Render(); else context.Notify("已在计划内"); }, Icon.Add24, true).M(6, 0, 0, 0));
        Render();
        return Kit.Shell("养成计划", "目标等级与材料预估 · 样例", commands,
            null, Kit.Scroll(list));
    }
}

internal static class ChallengePreview
{
    private sealed record Stage(string Name, string Hint, string Enemy, string[] Team, string Result, int Stars);
    private static readonly IReadOnlyDictionary<string, (string Title, string[] Periods, Stage[] Stages)> Modes =
        new Dictionary<string, (string, string[], Stage[])>
        {
            ["defense"] = ("式舆防卫战", new[] { "第 16 期", "第 15 期" },
                new[] { new Stage("临界节点 01", "上半 · 冰弱", "装甲哈提", new[] { "艾莲", "莱卡恩", "苍角" }, "01:34", 3),
                    new Stage("临界节点 02", "下半 · 以太弱", "未知复合侵蚀体", new[] { "朱鸢", "青衣", "妮可" }, "02:06", 3),
                    new Stage("临界节点 03", "双路防守", "「霸主侵蚀体·庞培」", new[] { "凯撒", "露西", "派派" }, "03:08", 2) }),
            ["assault"] = ("危局强袭战", new[] { "本期样例", "上期样例" },
                new[] { new Stage("恶名狩猎 · 01", "破韧特化", "冥宁芙·双子", new[] { "星见雅", "月城柳", "苍角" }, "41,200 分", 3),
                    new Stage("恶名狩猎 · 02", "元素压制", "牲鬼·布林格", new[] { "朱鸢", "青衣", "妮可" }, "36,750 分", 3),
                    new Stage("恶名狩猎 · 03", "持续输出", "「霸主侵蚀体·庞培」", new[] { "莱特", "露西", "派派" }, "18,600 分", 2) }),
            ["hollow"] = ("零号空洞", new[] { "本周探索", "上周探索" },
                new[] { new Stage("迷失之地", "侵蚀强度 8", "装甲哈提", new[] { "星见雅", "月城柳", "苍角" }, "探索完成", 3),
                    new Stage("枯败花圃", "挑战难度 IV", "未知复合侵蚀体", new[] { "艾莲", "莱卡恩", "苍角" }, "探索完成", 3),
                    new Stage("悬赏委托", "本周目标", "「霸主侵蚀体·庞培」", new[] { "朱鸢", "青衣", "妮可" }, "进行中", 1) })
        };

    public static FrameworkElement Build(string route, PageContext context)
    {
        var mode = Modes[route];
        var body = new ContentControl();
        var period = 0;
        var tab = 0;
        void Render()
        {
            var stages = (period == 0 ? mode.Stages : mode.Stages.Reverse()).ToArray();
            var stack = Kit.V(Kit.Card(Kit.Cols("*", "*", "*")
                .Put(Kit.Stat("周期", mode.Periods[period]), 0, 0).Put(Kit.Stat("挑战记录", stages.Length.ToString()), 0, 1)
                .Put(Kit.Stat("累计星级", $"{stages.Sum(x => x.Stars)} / {stages.Length * 3}", valueColor: Kit.Gold), 0, 2)).M(0, 0, 0, 9));
            foreach (var stage in stages)
            {
                var team = Kit.H(stage.Team.Select(name => (UIElement)GameArt.Tile(name, 38).M(0, 0, 5, 0)).ToArray());
                var detail = tab == 0 ? Kit.V(Kit.Title(stage.Name, 16), Kit.Muted(stage.Hint).M(0, 4, 0, 6), team)
                    : Kit.V(Kit.H(GameArt.Tile(stage.Enemy, 45), Kit.Muted("敌方首领").M(6, 0, 0, 0)), team.M(0, 7, 0, 0));
                var row = Kit.Cols("*", "150", "105").Put(detail, 0, 0)
                    .Put(Kit.V(Kit.Title(stage.Result), GameArt.Tile(stage.Enemy, 35)), 0, 1).Put(Kit.Stars(stage.Stars), 0, 2);
                stack.Children.Add(Kit.Card(row, 14).M(0, 0, 0, 8));
            }
            body.Content = stack;
        }
        var tabs = new TabBar(0, "战绩总览", "敌人与阵容").On(index => { tab = index; Render(); });
        var toolbar = Kit.H(Kit.Combo(mode.Periods, 0, (index, _) => { period = index; Render(); }, 145),
            Kit.Btn("刷新记录", () => { Render(); context.Notify("已刷新本地样例战绩"); }, Icon.ArrowClockwise24).M(6, 0, 0, 0));
        Render();
        return Kit.Shell(mode.Title, "周期战绩 · 本地样例", toolbar, tabs, Kit.Scroll(body));
    }
}
