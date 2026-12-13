using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Models.Samples;
using AliceToolkit.Services;
using AliceToolkit.Services.Samples;
using AliceToolkit.Views.Controls;
using Icon = Wpf.Ui.Controls.SymbolRegular;
using static AliceToolkit.Views.Pages.Library.UiKit;

namespace AliceToolkit.Views.Pages.Library;

internal static class WikiPreview
{
    private static FrameworkElement Entry(string name, string kind, string secondary, string? rank = null)
    {
        var metadata = VStack(4, Heading(kind, 13), Muted(secondary, 12, true));
        var row = Columns((Px(62), GameArt.Tile(name, 52)), (Star(), metadata),
            (AutoLen, rank == null ? new Border() : RankBadge(rank)));
        row.ToolTip = name;
        return row;
    }

    public static FrameworkElement AgentPage(PageContext context)
    {
        var agents = SampleStore.Agents;
        return MasterDetail.Build(new WikiSpec<AgentInfo>
        {
            Title = "代理人资料",
            Subtitle = $"{agents.Count} 位代理人 · 本地样例",
            SearchPlaceholder = "搜索代理人、阵营",
            Source = agents,
            Id = agent => agent.Id,
            InitialId = SampleStore.TakePending("agentWiki"),
            SearchText = agent => $"{agent.Name} {agent.Faction} {agent.Attribute} {agent.Specialty}",
            Filters =
            [
                new("属性", ["全部属性", "物理", "火", "冰", "电", "以太"], (agent, key) => agent.Attribute == key),
                new("特性", ["全部特性", "强攻", "击破", "异常", "支援", "防护"], (agent, key) => agent.Specialty == key)
            ],
            Sorts = [new("按稀有度", items => items.OrderByDescending(agent => agent.Rank)), new("按名称", items => items.OrderBy(agent => agent.Name))],
            Favorite = agent => SampleStore.FavoriteAgents.Contains(agent.Id),
            ListItem = agent => Entry(agent.Name, $"{agent.Attribute} · {agent.Specialty}", agent.Faction, agent.Rank),
            Detail = (agent, handle) =>
            {
                var headline = HStack(10, GameArt.Tile(agent.Name, 94),
                    VStack(6, HStack(6, AttrChip(agent.Attribute), Chip(agent.Specialty)), Chip(agent.Faction)));
                var commands = HStack(6,
                    Btn(SampleStore.FavoriteAgents.Contains(agent.Id) ? "取消收藏" : "收藏", Icon.Star24, () =>
                    {
                        if (!SampleStore.FavoriteAgents.Add(agent.Id)) SampleStore.FavoriteAgents.Remove(agent.Id);
                        handle.Refresh();
                    }),
                    Btn("加入养成计划", Icon.Add24, () =>
                    {
                        SampleStore.AddToPlan(agent.Name);
                        context.Notify("已加入养成计划");
                        context.Navigate("cultivation");
                    }, true));
                var gear = agent.RecommendedEngines.Select(name => (UIElement)GameArt.Link(name, 50, () =>
                {
                    var engine = SampleStore.FindEngine(name);
                    if (engine is null) { context.Notify("此条目仅展示推荐图标"); return; }
                    SampleStore.SetPending("engineWiki", engine.Id);
                    context.Navigate("engineWiki");
                })).ToArray();

                return VStack(10,
                    Card(VStack(10, headline, Muted(agent.Description, 13, true), commands)),
                    Section("基础属性", StatTiles(3,
                        [("生命值", Heading(agent.HpMax.ToString("N0"), 23)), ("攻击力", Heading(agent.AtkMax.ToString("N0"), 23)),
                         ("防御力", Heading(agent.DefMax.ToString("N0"), 23))])),
                    Section("推荐音擎与驱动盘", VStack(7, Wrap(gear),
                        Wrap(agent.DiscSets.Select(name => (UIElement)GameArt.Tile(name, 44)).ToArray()))),
                    Section("技能", VStack(7, agent.Skills.Select(skill => (UIElement)Inset(VStack(4,
                        Heading($"{skill.Category} · {skill.Name}", 14), Muted(skill.Description, 12, true)))).ToArray())));
            }
        });
    }

    public static FrameworkElement EnginePage(PageContext context)
    {
        return MasterDetail.Build(new WikiSpec<EngineInfo>
        {
            Title = "音擎资料",
            Subtitle = $"{SampleStore.Engines.Count} 件音擎 · 本地样例",
            SearchPlaceholder = "搜索音擎名称",
            Source = SampleStore.Engines,
            Id = engine => engine.Id,
            InitialId = SampleStore.TakePending("engineWiki"),
            SearchText = engine => $"{engine.Name} {engine.Specialty} {engine.Signature}",
            Filters = [new("稀有度", ["全部稀有度", "S", "A"], (engine, rank) => engine.Rank == rank),
                new("特性", ["全部特性", "强攻", "击破", "异常", "支援", "防护"], (engine, spec) => engine.Specialty == spec)],
            Sorts = [new("按稀有度", items => items.OrderByDescending(engine => engine.Rank)), new("按攻击力", items => items.OrderByDescending(engine => engine.AtkMax))],
            ListItem = engine => Entry(engine.Name, engine.Specialty, engine.SubStat, engine.Rank),
            Detail = (engine, _) =>
            {
                var effect = Muted("", 13, true);
                void Refine(string stage)
                {
                    var index = int.Parse(stage.AsSpan(0, 1), CultureInfo.InvariantCulture) - 1;
                    effect.Text = string.Format(CultureInfo.InvariantCulture, engine.EffectTemplate,
                        engine.RefineValues.Select(values => (object)values[index]).ToArray());
                }
                Refine("1 阶");
                var signature = SampleStore.FindAgent(engine.Signature);
                var source = VStack(8, Muted(engine.Source));
                if (signature is not null && engine.Signature.Length > 0)
                {
                    AddV(source, GameArt.Link(signature.Name, 46, () =>
                    {
                        SampleStore.SetPending("agentWiki", signature.Id);
                        context.Navigate("agentWiki");
                    }), 7);
                }
                return VStack(10,
                    Card(VStack(12,
                        HStack(10, GameArt.Tile(engine.Name, 90), HStack(6, RankBadge(engine.Rank), Chip(engine.Specialty))),
                        Muted(engine.Description, 13, true))),
                    Section("满级属性", StatTiles(2,
                        [("基础攻击力", Heading(engine.AtkMax.ToString("N0"), 23)), (engine.SubStat, Heading($"{engine.SubMax}{engine.SubUnit}", 23))])),
                    Section(engine.EffectName, effect, Combo(["1 阶", "2 阶", "3 阶", "4 阶", "5 阶"], 0, Refine, 90)),
                    Section("获取途径", source));
            }
        });
    }

    public static FrameworkElement EnemyPage(PageContext context)
    {
        return MasterDetail.Build(new WikiSpec<EnemyInfo>
        {
            Title = "敌人资料",
            Subtitle = $"{SampleStore.Enemies.Count} 个敌人 · 本地样例",
            SearchPlaceholder = "搜索敌人或阵营",
            Source = SampleStore.Enemies,
            Id = enemy => enemy.Id,
            InitialId = SampleStore.TakePending("enemyWiki"),
            SearchText = enemy => $"{enemy.Name} {enemy.Faction} {enemy.Category}",
            Filters = [new("类别", new[] { "全部类别" }.Concat(SampleStore.Enemies.Select(enemy => enemy.Category).Distinct()).ToArray(),
                (enemy, type) => enemy.Category == type)],
            ListItem = enemy => Entry(enemy.Name, enemy.Category, enemy.Faction),
            Detail = (enemy, _) =>
            {
                var note = Input("策略备注", SampleStore.EnemyNotes.GetValueOrDefault(enemy.Id, ""));
                var counters = enemy.Counters.Select(name => (UIElement)GameArt.Link(name, 46, () =>
                {
                    var agent = SampleStore.FindAgent(name);
                    if (agent is null) { context.Notify("此条目仅展示推荐图标"); return; }
                    SampleStore.SetPending("agentWiki", agent.Id);
                    context.Navigate("agentWiki");
                }));
                return VStack(10,
                    Card(VStack(10, HStack(10, GameArt.Tile(enemy.Name, 84),
                        Muted($"{enemy.Category} · {enemy.Faction}")), Muted(enemy.Description, 13, true))),
                    Section("属性与抗性", VStack(8, KeyValues([("基础生命", enemy.BaseHp.ToString("N0")), ("基础防御", enemy.BaseDef.ToString("N0")),
                        ("类别", enemy.Category)]),
                        Heading("弱点", 13), Wrap(enemy.Weak.Select(element => (UIElement)AttrChip(element)).ToArray()),
                        Heading("抗性", 13), Wrap(enemy.Resist.Select(element => (UIElement)AttrChip(element)).ToArray()))),
                    Section("战斗机制", VStack(7, enemy.Mechanics.Select(mechanic => (UIElement)Inset(VStack(4,
                        Heading(mechanic.Title, 14), Muted(mechanic.Text, 12, true)))).ToArray())),
                    Section("推荐代理人", Wrap(counters.ToArray())),
                    Section("样例掉落", Wrap(enemy.Drops.Where(name => GameMediaCatalog.Icon(name) is not null)
                        .Select(name => (UIElement)GameArt.Tile(name, 44)).ToArray())),
                    Section("策略备注", VStack(7, note, Btn("保存样例备注", Icon.Save24, () =>
                    {
                        SampleStore.EnemyNotes[enemy.Id] = note.Text;
                        context.Notify("已更新本次预览的备注");
                    }))));
            }
        });
    }
}
