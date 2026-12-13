using System;
using System.Collections.Generic;

namespace AliceToolkit.Models.Samples;

public sealed record SkillInfo(string Category, string Name, string Description, double BaseMultiplier, double PerLevel);

public sealed class AgentInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Rank { get; init; }
    public required string Attribute { get; init; }
    public required string Specialty { get; init; }
    public required string AttackType { get; init; }
    public required string Faction { get; init; }
    public required string Version { get; init; }
    public required string Description { get; init; }
    public double HpMax { get; init; }
    public double AtkMax { get; init; }
    public double DefMax { get; init; }
    public int Impact { get; init; }
    public int AnomalyMastery { get; init; }
    public int AnomalyProficiency { get; init; }
    public double CritRate { get; init; } = 5;
    public double CritDamage { get; init; } = 50;
    public required string[] RecommendedEngines { get; init; }
    public required string[] DiscSets { get; init; }
    public required string[] Teammates { get; init; }
    public required IReadOnlyList<SkillInfo> Skills { get; init; }
    public required IReadOnlyList<(string Title, string Text)> Mindscapes { get; init; }
}

public sealed class EngineInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Rank { get; init; }
    public required string Specialty { get; init; }
    public double AtkMax { get; init; }
    public required string SubStat { get; init; }
    public double SubMax { get; init; }
    public string SubUnit { get; init; } = "%";
    public required string EffectName { get; init; }
    public required string EffectTemplate { get; init; }
    public required double[][] RefineValues { get; init; }
    public string Signature { get; init; } = "";
    public required string Source { get; init; }
    public required string Description { get; init; }
}

public sealed class EnemyInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Faction { get; init; }
    public required string Description { get; init; }
    public double BaseHp { get; init; }
    public double BaseDef { get; init; }
    public double Stun { get; init; }
    public required string[] Weak { get; init; }
    public required string[] Resist { get; init; }
    public required IReadOnlyList<(string Title, string Text)> Mechanics { get; init; }
    public required string[] Locations { get; init; }
    public required string[] Drops { get; init; }
    public required string[] Counters { get; init; }
}

public sealed class PluginInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Author { get; init; }
    public string Version { get; set; } = "1.0.0";
    public string LatestVersion { get; set; } = "1.0.0";
    public required string Category { get; init; }
    public required string Summary { get; init; }
    public required string Description { get; init; }
    public required string[] Permissions { get; init; }
    public double SizeMb { get; init; }
    public double Rating { get; init; }
    public int Downloads { get; init; }
    public bool Installed { get; set; }
    public bool Enabled { get; set; }
    public bool Featured { get; init; }
    public required string[] Changelog { get; init; }
    public bool HasUpdate => Installed && Version != LatestVersion;
}

public sealed record FeedbackMessage(bool FromUser, string Author, string Text, DateTime Time);

public sealed class FeedbackThread
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Category { get; init; }
    public string Status { get; set; } = "待处理";
    public DateTime Created { get; init; }
    public List<FeedbackMessage> Messages { get; } = new();
}

public sealed class PassportDevice
{
    public required string Name { get; init; }
    public required string LastSeen { get; init; }
    public bool IsCurrent { get; init; }
}

public sealed class PassportState
{
    public bool SignedIn { get; set; }
    public string Nickname { get; set; } = "爱丽丝样例用户";
    public string PassportId { get; init; } = "ALC-2048-0716";
    public string MaskedEmail { get; init; } = "a****@example.com";
    public string RegisteredAt { get; init; } = "2024-07-04";
    public DateTime? LastSync { get; set; }
    public Dictionary<string, bool> Sync { get; } = new()
    {
        ["养成计划"] = true,
        ["界面与偏好设置"] = true,
        ["插件启用状态"] = false,
        ["资料收藏与笔记"] = true,
    };
    public List<PassportDevice> Devices { get; } = new()
    {
        new PassportDevice { Name = "当前设备 · Windows 11", LastSeen = "在线", IsCurrent = true },
        new PassportDevice { Name = "书房台式机 · Windows 10", LastSeen = "3 天前" },
        new PassportDevice { Name = "笔记本 · Windows 11", LastSeen = "2 周前" },
    };
    public List<string> Perks { get; } = new() { "基础云同步（样例）" };
}
