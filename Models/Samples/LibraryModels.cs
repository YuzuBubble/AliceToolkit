using System;
using System.Collections.Generic;

namespace AliceToolkit.Models.Samples;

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

public sealed class PassportDevice
{
    public required string Name { get; init; }
    public required string LastSeen { get; init; }
    public bool IsCurrent { get; init; }
}

public sealed class PassportState
{
    public bool SignedIn { get; set; }
    public string Nickname { get; set; } = "";
    public string PassportId { get; init; } = "";
    public string MaskedEmail { get; init; } = "";
    public string RegisteredAt { get; init; } = "";
    public DateTime? LastSync { get; set; }
    public Dictionary<string, bool> Sync { get; } = new()
    {
        ["养成计划"] = true,
        ["界面与偏好设置"] = true,
        ["插件启用状态"] = false,
        ["资料收藏与笔记"] = true,
    };
    public List<PassportDevice> Devices { get; } = [];
    public List<string> Perks { get; } = [];
}
