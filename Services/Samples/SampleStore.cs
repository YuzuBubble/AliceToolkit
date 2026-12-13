using System;
using System.Collections.Generic;
using System.Linq;
using AliceToolkit.Models.Samples;

namespace AliceToolkit.Services.Samples;

/// <summary>纯内存样例数据，不联网、不读写文件。</summary>
internal static class SampleStore
{
    private static readonly Dictionary<string, string> PendingSelections = new();

    public static IReadOnlyList<AgentInfo> Agents { get; } = BuildAgents();
    public static IReadOnlyList<EngineInfo> Engines { get; } = BuildEngines();
    public static IReadOnlyList<EnemyInfo> Enemies { get; } = BuildEnemies();

    public static HashSet<string> FavoriteAgents { get; private set; } = null!;
    public static Dictionary<string, bool[]> MindscapeState { get; private set; } = null!;
    public static List<string> CultivationPlan { get; private set; } = null!;
    public static Dictionary<string, string> EnemyNotes { get; private set; } = null!;
    public static List<PluginInfo> Plugins { get; private set; } = null!;
    public static List<FeedbackThread> Feedback { get; private set; } = null!;
    public static PassportState Passport { get; private set; } = null!;

    static SampleStore() => Initialize();

    private static void Initialize()
    {
        FavoriteAgents = new HashSet<string> { "ellen" };
        MindscapeState = new Dictionary<string, bool[]>();
        CultivationPlan = new List<string>();
        EnemyNotes = new Dictionary<string, string>();
        Plugins = BuildPlugins();
        Feedback = BuildFeedback();
        Passport = new PassportState();
    }

    public static void SetPending(string route, string id) => PendingSelections[route] = id;

    public static string? TakePending(string route) =>
        PendingSelections.Remove(route, out var id) ? id : null;

    public static bool[] Mindscapes(string agentId)
    {
        if (!MindscapeState.TryGetValue(agentId, out var state))
        {
            state = new bool[6];
            MindscapeState[agentId] = state;
        }
        return state;
    }

    public static bool AddToPlan(string name)
    {
        if (CultivationPlan.Contains(name)) return false;
        CultivationPlan.Add(name);
        return true;
    }

    public static AgentInfo? FindAgent(string name) =>
        Agents.FirstOrDefault(a => a.Name == name) ??
        Agents.FirstOrDefault(a => a.Name.StartsWith(name, StringComparison.Ordinal));

    public static EngineInfo? FindEngine(string name) => Engines.FirstOrDefault(e => e.Name == name);

    // ---------------- 代理人 ----------------
    private static string Dmg(string attr) => attr == "物理" ? "物理伤害" : $"{attr}属性伤害";

    private static AgentInfo A(string id, string name, string rank, string attr, string spec, string atkType,
        string faction, string version, string code, string desc, double hp, double atk, double def,
        int impact, int mastery, int prof, string[] engines, string[] discs, string[] team)
    {
        double r = rank == "S" ? 1.0 : 0.88;
        string dmg = Dmg(attr);
        var skills = new List<SkillInfo>
        {
            new("普通攻击", $"{code}·连段", $"向前方发动至多四段{atkType}攻击，造成{dmg}。末段命中时额外积攒能量。", 62 * r, 5.8 * r),
            new("闪避", $"{code}·回避", $"快速闪避并获得短暂无敌；极限闪避后可衔接冲刺攻击，造成{dmg}。", 48 * r, 4.4 * r),
            new("支援技", $"{code}·援护", "快速支援：切入战场并发动突进攻击；招架支援时承受伤害降低。", 70 * r, 6.4 * r),
            new("特殊技", $"{code}·强化特殊技", $"消耗能量发动强化特殊技，期间抗打断等级提升，造成大量{dmg}与失衡值。", 320 * r, 29 * r),
            new("连携技", $"{code}·终结技", $"喧响值满时发动终结技，对范围内敌人造成高额{dmg}，并为下一位登场代理人回复能量。", 980 * r, 89 * r),
        };
        var minds = new List<(string, string)>
        {
            ("影画 1 · 开幕", $"{code}系强化特殊技的能量消耗降低 10 点，命中时额外造成一次{dmg}。"),
            ("影画 2 · 走位", $"处于{spec}姿态时，暴击率提高 10%，持续 8 秒。"),
            ("影画 3 · 特写", "普通攻击、闪避、支援技、特殊技、连携技等级 +2。"),
            ("影画 4 · 长镜头", $"连携技命中后，全队{dmg}提高 12%，持续 12 秒。"),
            ("影画 5 · 剪辑", "普通攻击、闪避、支援技、特殊技、连携技等级 +2。"),
            ("影画 6 · 终幕", $"终结技释放后进入“谢幕”状态，下一次强化特殊技伤害提高 120%，并额外造成一次{dmg}。"),
        };
        return new AgentInfo
        {
            Id = id, Name = name, Rank = rank, Attribute = attr, Specialty = spec, AttackType = atkType,
            Faction = faction, Version = version, Description = desc, HpMax = hp, AtkMax = atk, DefMax = def,
            Impact = impact, AnomalyMastery = mastery, AnomalyProficiency = prof,
            CritRate = spec == "强攻" ? 19.4 : 5, CritDamage = spec == "强攻" ? 50 : 50,
            RecommendedEngines = engines, DiscSets = discs, Teammates = team, Skills = skills, Mindscapes = minds,
        };
    }

    private static IReadOnlyList<AgentInfo> BuildAgents() => new[]
    {
        A("ellen", "艾莲·乔", "S", "冰", "强攻", "斩击", "维多利亚家政", "1.0", "鲨牙",
            "维多利亚家政的女仆，嘴上嫌麻烦、出手却干净利落。擅长以冲刺蓄力的剪刀攻击打出高额冰属性伤害。",
            7673, 938, 606, 93, 93, 94, new[] { "深海访客", "硫磺石", "街头巨星" }, new[] { "极地重金属", "啄木鸟电音" }, new[] { "莱卡恩", "苍角", "青衣" }),
        A("miyabi", "星见雅", "S", "冰", "异常", "斩击", "对空洞特别行动部第六课", "1.4", "霜月",
            "对空洞六课课长，刀法凌厉。可触发特殊的“烈霜”异常，样例数据中按冰属性归类。",
            7673, 880, 606, 86, 116, 238, new[] { "霰落星殿", "淬锋钳刺" }, new[] { "折枝剑歌", "极地重金属" }, new[] { "莱卡恩", "苍角", "柳" }),
        A("zhuyuan", "朱鸢", "S", "以太", "强攻", "穿透", "刑侦特勤组", "1.0", "制压",
            "治安局刑侦特勤组的干练警官，以霰弹枪压制处于失衡状态的目标。",
            7483, 919, 600, 90, 90, 93, new[] { "防暴者VI型", "硫磺石", "街头巨星" }, new[] { "混沌重金属", "啄木鸟电音" }, new[] { "青衣", "妮可", "安比" }),
        A("qingyi", "青衣", "S", "电", "击破", "打击", "刑侦特勤组", "1.1", "醉花",
            "治安局的仿生人警员，以连绵棍法快速累积失衡，并提升队友伤害。",
            8250, 758, 612, 136, 94, 93, new[] { "玉壶青冰", "燃狱齿轮", "拘缚者" }, new[] { "震星迪斯科", "摇摆爵士" }, new[] { "朱鸢", "妮可", "简" }),
        A("jane", "简", "S", "物理", "异常", "斩击", "刑侦特勤组", "1.1", "鼠步",
            "潜伏在黑市的卧底调查员，身法灵巧，擅长叠加物理异常。",
            7788, 880, 606, 86, 112, 200, new[] { "淬锋钳刺", "霰落星殿" }, new[] { "獠牙重金属", "自由蓝调" }, new[] { "青衣", "妮可", "赛斯" }),
        A("lycaon", "莱卡恩", "S", "冰", "击破", "打击", "维多利亚家政", "1.0", "狼影",
            "维多利亚家政的管家，绅士风度下藏着狼一般的利爪，可降低敌人冰抗。",
            8416, 729, 600, 119, 91, 90, new[] { "拘缚者", "燃狱齿轮" }, new[] { "震星迪斯科", "摇摆爵士" }, new[] { "艾莲·乔", "苍角", "星见雅" }),
        A("koleda", "珂蕾妲", "S", "火", "击破", "打击", "白祇重工", "1.0", "锤炎",
            "白祇重工的社长，抡起巨锤便能让敌人瞬间失衡。",
            8128, 737, 595, 134, 96, 93, new[] { "燃狱齿轮", "玉壶青冰" }, new[] { "震星迪斯科", "炎狱重金属" }, new[] { "本·比格", "比利·奇德", "艾莲·乔" }),
        A("anby", "安比·德玛拉", "A", "电", "击破", "斩击", "狡兔屋", "1.0", "雷切",
            "狡兔屋的沉默剑士，偏爱汉堡与老电影，操作简单的失衡位。",
            7120, 659, 560, 118, 93, 90, new[] { "燃狱齿轮", "拘缚者" }, new[] { "震星迪斯科", "雷暴重金属" }, new[] { "妮可", "比利·奇德" }),
        A("nicole", "妮可·德玛拉", "A", "以太", "支援", "打击", "狡兔屋", "1.0", "以太弹",
            "狡兔屋老板，财迷但讲义气，能用以太力场聚怪并降低敌人防御。",
            8146, 649, 622, 88, 90, 93, new[] { "啜泣摇篮" }, new[] { "摇摆爵士", "混沌爵士" }, new[] { "朱鸢", "安比" }),
        A("soukaku", "苍角", "A", "冰", "支援", "斩击", "对空洞特别行动部第六课", "1.0", "旗风",
            "六课的副课长，一心惦记着吃饭，挥舞大旗为队友提供攻击力加成。",
            7246, 659, 592, 86, 96, 93, new[] { "啜泣摇篮" }, new[] { "摇摆爵士", "极地重金属" }, new[] { "艾莲·乔", "星见雅" }),
        A("billy", "比利·奇德", "A", "物理", "强攻", "穿透", "狡兔屋", "1.0", "星徽",
            "狡兔屋的仿生人枪手，“星徽骑士”的忠实粉丝。",
            6907, 787, 580, 91, 90, 93, new[] { "街头巨星", "家政员" }, new[] { "獠牙重金属", "啄木鸟电音" }, new[] { "妮可", "安比" }),
        A("ben", "本·比格", "A", "火", "防护", "打击", "白祇重工", "1.0", "账本",
            "白祇重工的会计兼护卫，能用护盾与格挡守护队友。",
            8770, 720, 700, 90, 90, 93, new[] { "比格气缸" }, new[] { "原始朋克", "震星迪斯科" }, new[] { "珂蕾妲", "比利·奇德" }),
    };

    // ---------------- 音擎 ----------------
    private static EngineInfo Eng(string id, string name, string rank, string spec, double atk, string sub, double subMax,
        string unit, string effectName, string template, double[][] values, string signature, string source, string desc) => new()
    {
        Id = id, Name = name, Rank = rank, Specialty = spec, AtkMax = atk, SubStat = sub, SubMax = subMax, SubUnit = unit,
        EffectName = effectName, EffectTemplate = template, RefineValues = values, Signature = signature, Source = source, Description = desc,
    };

    private static IReadOnlyList<EngineInfo> BuildEngines() => new[]
    {
        Eng("deepsea", "深海访客", "S", "强攻", 713, "暴击率", 24, "%", "海洋的回响",
            "冰属性伤害提高 {0}%；普通攻击命中敌人时，装备者暴击率提高 {1}%，持续 8 秒。",
            new double[][] { new double[] { 25, 31.5, 38, 44.5, 50 }, new double[] { 10, 12.5, 15, 17.5, 20 } }, "艾莲·乔", "独家频段", "造型如深海鱼骨的剪刀型音擎。"),
        Eng("hailstorm", "霰落星殿", "S", "异常", 713, "暴击率", 24, "%", "落霜",
            "冰属性伤害提高 {0}%；释放强化特殊技或终结技后，异常积蓄效率提高 {1}%，持续 15 秒。",
            new double[][] { new double[] { 15, 17.2, 19.5, 21.7, 24 }, new double[] { 20, 25, 30, 35, 40 } }, "星见雅", "独家频段", "刀镡缀着星砂的古风音擎。"),
        Eng("riot", "防暴者VI型", "S", "强攻", 713, "暴击率", 24, "%", "压制射击",
            "暴击伤害提高 {0}%；对处于失衡状态的敌人造成的以太伤害提高 {1}%。",
            new double[][] { new double[] { 30, 37.5, 45, 52.5, 60 }, new double[] { 18, 22.5, 27, 31.5, 36 } }, "朱鸢", "独家频段", "治安局制式霰弹枪的改装版本。"),
        Eng("teapot", "玉壶青冰", "S", "击破", 713, "冲击力", 18, "%", "茶歇时间",
            "冲击力提高 {0}%；队伍中其他成员造成的普通攻击伤害提高 {1}%。",
            new double[][] { new double[] { 10, 11.5, 13, 14.5, 16 }, new double[] { 12, 14, 16, 18, 20 } }, "青衣", "独家频段", "壶身冰裂纹清晰的茶器型音擎。"),
        Eng("clasp", "淬锋钳刺", "S", "异常", 713, "攻击力", 30, "%", "利刃",
            "异常精通提高 {0} 点；物理异常积蓄效率提高 {1}%。",
            new[] { new double[] { 75, 86, 97, 108, 120 }, new double[] { 25, 30, 35, 40, 45 } }, "简", "独家频段", "钳刺状的双刃匕首。"),
        Eng("restraint", "拘缚者", "S", "击破", 684, "冲击力", 18, "%", "锁链",
            "冲击力提高 {0}%；释放强化特殊技后，全队物理与冰属性伤害提高 {1}%。",
            new double[][] { new double[] { 10, 11.5, 13, 14.5, 16 }, new double[] { 12, 14, 16, 18, 20 } }, "莱卡恩", "常驻频段", "缠绕锁链的拳套型音擎。"),
        Eng("gear", "燃狱齿轮", "S", "击破", 684, "冲击力", 18, "%", "灼热",
            "冲击力提高 {0}%；进入战场后，失衡值积累效率提高 {1}%，持续 10 秒。",
            new double[][] { new double[] { 10, 11.5, 13, 14.5, 16 }, new double[] { 25, 31.5, 38, 44.5, 50 } }, "珂蕾妲", "常驻频段", "嵌着发烫齿轮的重型锤头。"),
        Eng("cradle", "啜泣摇篮", "S", "支援", 684, "能量自动回复", 60, "%", "安抚",
            "装备者在场时，队伍全员造成的伤害提高 {0}%，之后每 3 秒额外提高 {1}%。",
            new double[][] { new double[] { 10, 11.5, 13, 14.5, 16 }, new double[] { 1.7, 2, 2.2, 2.5, 2.8 } }, "", "常驻频段", "外形如摇篮的音乐盒。"),
        Eng("brimstone", "硫磺石", "S", "强攻", 684, "攻击力", 30, "%", "淬火",
            "普通攻击命中时，攻击力提高 {0}%，最多叠加 8 层，持续 10 秒。",
            new double[][] { new double[] { 3.5, 4.4, 5.3, 6.2, 7 } }, "", "常驻频段", "带有硫磺色晶簇的手炮。"),
        Eng("starlight", "街头巨星", "A", "强攻", 594, "攻击力", 25, "%", "聚光",
            "释放连携技时获得 1 层“聚光”，终结技伤害每层提高 {0}%，最多 3 层。",
            new double[][] { new double[] { 15, 17.5, 20, 22.5, 25 } }, "", "音擎调频", "印着街头涂鸦的麦克风。"),
        Eng("housekeeper", "家政员", "A", "强攻", 594, "攻击力", 25, "%", "清扫",
            "非在场时每秒回复 {0} 点能量；强化特殊技命中后物理伤害提高 {1}%。",
            new double[][] { new double[] { 0.45, 0.5, 0.58, 0.65, 0.72 }, new double[] { 3, 3.5, 4, 4.4, 4.8 } }, "", "音擎调频", "多功能清洁工具改装件。"),
        Eng("cylinder", "比格气缸", "A", "防护", 594, "防御力", 40, "%", "缓冲",
            "受到的伤害降低 {0}%；招架后下一次攻击伤害提高 {1}%。",
            new double[][] { new double[] { 7, 8, 9, 10, 11 }, new double[] { 20, 24, 28, 32, 36 } }, "", "音擎调频", "工业气缸改造的护具。"),
    };

    // ---------------- 敌人 ----------------
    private static EnemyInfo E(string id, string name, string category, string faction, string desc, double hp, double def,
        double stun, string[] weak, string[] resist, (string, string)[] mechanics, string[] locations, string[] drops, string[] counters) => new()
    {
        Id = id, Name = name, Category = category, Faction = faction, Description = desc, BaseHp = hp, BaseDef = def, Stun = stun,
        Weak = weak, Resist = resist, Mechanics = mechanics, Locations = locations, Drops = drops, Counters = counters,
    };

    private static IReadOnlyList<EnemyInfo> BuildEnemies() => new[]
    {
        E("butcher", "恶名·死路屠夫", "恶名", "以骸", "以骸化的重型机械体，挥舞巨型链锯与爪臂，攻势沉重但出手前摇明显。",
            18600, 952, 3000, new[] { "冰", "电" }, new[] { "火" },
            new[] { ("链锯突进", "大范围直线冲锋，出手前身体泛红光，可通过极限闪避反制。"), ("过热核心", "累计受到足量冰属性伤害后核心暴露，进入易失衡状态。") },
            new[] { "零号空洞 · 危局强袭（样例）", "恶名狩猎" }, new[] { "屠夫的锯齿刃片（样例）", "丁尼", "代理人记录" }, new[] { "艾莲·乔", "青衣", "莱卡恩" }),
        E("dullahan", "恶名·杜拉罕", "恶名", "以骸", "没有头颅的骑士型以骸，挥舞长枪发动多段突刺，冲锋路线带有残影。",
            17200, 880, 2800, new[] { "电" }, new[] { "冰" },
            new[] { ("残影冲锋", "连续三次冲锋，最后一次带有黄色闪光，可招架支援。"), ("断首形态", "生命低于 50% 时进入强化形态，攻击附带以太爆炸。") },
            new[] { "恶名狩猎", "式舆防卫战（样例）" }, new[] { "骑士的残破铠片（样例）", "丁尼" }, new[] { "青衣", "安比·德玛拉", "朱鸢" }),
        E("nymph", "冥宁芙·双子", "恶名", "以骸", "漂浮的女性形态以骸，以藤蔓与以太花粉控制场地。",
            15800, 820, 2600, new[] { "以太" }, new[] { "物理" },
            new[] { ("花粉领域", "在场地生成持续伤害区域，需要切换代理人离开区域。"), ("藤蔓缠绕", "命中后束缚当前代理人，快速支援可解除。") },
            new[] { "恶名狩猎" }, new[] { "宁芙的枯萎花冠（样例）", "丁尼" }, new[] { "朱鸢", "妮可·德玛拉", "青衣" }),
        E("hunter", "哈提", "普通", "以骸", "空洞中常见的四足以骸，成群出现，扑咬速度快。",
            2400, 560, 600, new[] { "火" }, Array.Empty<string>(),
            new[] { ("扑咬", "短距离突进攻击，常与同伴交替出手。") },
            new[] { "旧都列车（样例）", "空洞调查" }, new[] { "以骸残片", "丁尼" }, new[] { "珂蕾妲", "本·比格" }),
        E("heavy", "法布提", "精英", "以骸", "披挂厚重甲壳的人形以骸，正面防御极高。",
            8800, 900, 1800, new[] { "物理", "电" }, new[] { "冰" },
            new[] { ("盾墙", "正面受到伤害大幅降低，需要绕后或打出失衡。"), ("震地", "跳起后砸地，造成环形冲击波。") },
            new[] { "空洞调查", "危局强袭（样例）" }, new[] { "重甲碎片（样例）", "丁尼" }, new[] { "简", "比利·奇德", "青衣" }),
        E("drone", "「捷足巡游者」", "普通", "失控机械", "失去控制的城市巡防无人机，会在空中持续射击。",
            1900, 480, 500, new[] { "电" }, new[] { "以太" },
            new[] { ("空中扫射", "保持距离持续射击，击落后可被追击。") },
            new[] { "六分街外围（样例）" }, new[] { "机械零件", "丁尼" }, new[] { "安比·德玛拉", "青衣" }),
        E("bomber", "重装炮手", "普通", "非法组织", "携带土制炸药的帮派成员，会向后撤并投掷爆炸物。",
            2100, 500, 550, new[] { "冰" }, new[] { "火" },
            new[] { ("投掷炸药", "落点有红色标识，爆炸会点燃地面。") },
            new[] { "布雷斯特工地（样例）" }, new[] { "丁尼", "代理人记录" }, new[] { "艾莲·乔", "苍角" }),
        E("core", "未知复合侵蚀体", "首领", "以骸", "由多种以骸融合而成的巨型侵蚀体，拥有多个阶段与弱点核心。",
            42000, 1100, 5200, new[] { "火", "以太" }, new[] { "冰", "电" },
            new[] { ("阶段转换", "生命降至 60% 与 30% 时转换阶段，期间无法造成失衡。"), ("核心暴露", "失衡后暴露三个核心，集中攻击可获得额外失衡时间。"), ("侵蚀浪潮", "全屏攻击，需在提示出现后立即闪避。") },
            new[] { "危局强袭 · 终局（样例）" }, new[] { "侵蚀核心（样例）", "高级代理人记录", "丁尼" }, new[] { "珂蕾妲", "朱鸢", "妮可·德玛拉" }),
    };

    // ---------------- 插件 ----------------
    private static List<PluginInfo> BuildPlugins() => new()
    {
        new PluginInfo
        {
            Id = "notes", Name = "实时便笺小组件", Author = "爱丽丝工作室", Version = "1.4.0", LatestVersion = "1.4.0", Category = "效率",
            Summary = "在桌面角落显示电量、活跃度与录像店状态。",
            Description = "以悬浮小窗形式展示样例账号的电量、每日活跃度、录像店经营与刮刮卡状态，支持透明度与位置调整（原型）。",
            Permissions = new[] { "读取本地样例账号", "显示桌面悬浮窗" }, SizeMb = 2.1, Rating = 4.8, Downloads = 12840,
            Installed = true, Enabled = true, Featured = true, Changelog = new[] { "1.4.0 新增紧凑模式", "1.3.2 修复电量满提醒重复" },
        },
        new PluginInfo
        {
            Id = "signal", Name = "调频记录分析", Author = "爱丽丝工作室", Version = "2.0.1", LatestVersion = "2.1.0", Category = "数据",
            Summary = "统计调频记录、保底进度与出货分布。",
            Description = "按独家频段、音擎频段、常驻频段统计调频记录，绘制保底进度条与出货分布（使用本地样例记录）。",
            Permissions = new[] { "读取本地样例调频记录" }, SizeMb = 4.6, Rating = 4.7, Downloads = 30211,
            Installed = true, Enabled = true, Changelog = new[] { "2.1.0 新增邦布频段统计", "2.0.1 优化大数据量渲染" },
        },
        new PluginInfo
        {
            Id = "disc", Name = "驱动盘评分器", Author = "新艾利都调律社", Version = "0.9.3", LatestVersion = "0.9.3", Category = "养成",
            Summary = "按代理人权重为驱动盘副词条打分。",
            Description = "为每位代理人设定副词条权重，对样例驱动盘进行评分与排序，并给出替换建议。",
            Permissions = new[] { "读取本地样例驱动盘" }, SizeMb = 3.2, Rating = 4.5, Downloads = 8721,
            Changelog = new[] { "0.9.3 新增星见雅权重模板" },
        },
        new PluginInfo
        {
            Id = "hollow", Name = "空洞地图标注", Author = "绳网观察员", Version = "1.1.0", LatestVersion = "1.1.0", Category = "工具",
            Summary = "为空洞调查格子添加个人标注与路线。",
            Description = "在样例空洞地图上标注事件格、宝箱与路线，支持导出为本地图片（原型中不写入文件）。",
            Permissions = new[] { "显示叠加层" }, SizeMb = 6.8, Rating = 4.3, Downloads = 5102,
            Changelog = new[] { "1.1.0 新增路线撤销" },
        },
        new PluginInfo
        {
            Id = "shot", Name = "截图自动归档", Author = "爱丽丝工作室", Version = "1.0.2", LatestVersion = "1.0.2", Category = "工具",
            Summary = "按日期与场景整理游戏截图。",
            Description = "监视样例截图目录并按日期归档（原型只模拟流程，不访问真实目录）。",
            Permissions = new[] { "访问截图目录（模拟）" }, SizeMb = 1.4, Rating = 4.1, Downloads = 3988,
            Installed = true, Enabled = false, Changelog = new[] { "1.0.2 修复文件名乱码" },
        },
        new PluginInfo
        {
            Id = "refine", Name = "音擎精炼计算器", Author = "调律社", Version = "0.5.0", LatestVersion = "0.5.0", Category = "养成",
            Summary = "对比不同精炼等级的收益。",
            Description = "选择代理人与音擎，计算不同精炼等级下的期望伤害差异，数据完全来自本地样例。",
            Permissions = new[] { "读取本地资料库" }, SizeMb = 0.9, Rating = 4.4, Downloads = 2310,
            Changelog = new[] { "0.5.0 首个公开预览" },
        },
    };

    // ---------------- 账号 ----------------
    private static List<FeedbackThread> BuildFeedback()
    {
        var t1 = new FeedbackThread { Id = "FB-1024", Title = "代理人资料筛选“以太”后列表偶尔为空", Category = "问题反馈", Status = "处理中", Created = DateTime.Now.AddDays(-3) };
        t1.Messages.Add(new FeedbackMessage(true, "我", "连续切换属性筛选几次后，左侧列表变成空白，需要重新打开页面。", DateTime.Now.AddDays(-3)));
        t1.Messages.Add(new FeedbackMessage(false, "爱丽丝助手", "感谢反馈！已在样例环境复现，预计下个原型版本修复。", DateTime.Now.AddDays(-2)));

        var t2 = new FeedbackThread { Id = "FB-1031", Title = "希望实时便笺支持电量满前 30 分钟提醒", Category = "功能建议", Status = "待处理", Created = DateTime.Now.AddDays(-1) };
        t2.Messages.Add(new FeedbackMessage(true, "我", "现在只能在电量满时提醒，希望可以自定义提前时间。", DateTime.Now.AddDays(-1)));

        var t3 = new FeedbackThread { Id = "FB-0998", Title = "设置页深色模式下文字对比度偏低", Category = "界面体验", Status = "已解决", Created = DateTime.Now.AddDays(-12) };
        t3.Messages.Add(new FeedbackMessage(true, "我", "部分说明文字在深色模式下几乎看不清。", DateTime.Now.AddDays(-12)));
        t3.Messages.Add(new FeedbackMessage(false, "爱丽丝助手", "已调整次要文字颜色，感谢你的耐心。", DateTime.Now.AddDays(-10)));

        return new List<FeedbackThread> { t2, t1, t3 };
    }
}
