using System.IO;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

public sealed class ModService : IModService
{
    private const string DisabledPrefix = "DISABLED";
    private static readonly string[] Keywords = ["blur", "fade", "transparency", "uid", "虚化"];
    private static readonly EnumerationOptions ScanOptions = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        IgnoreInaccessible = false
    };

    public IReadOnlyList<ModIni> Scan(string modsDirectory)
    {
        var root = ResolveRoot(modsDirectory);
        return Directory.EnumerateFiles(root, "*", ScanOptions)
            .Where(IsIni)
            .Select(path => Describe(Path.GetRelativePath(root, path)))
            .OrderBy(mod => mod.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public ModIni SetEnabled(string modsDirectory, ModIni mod, bool enabled)
    {
        var root = ResolveRoot(modsDirectory);
        var source = Path.GetFullPath(Path.Combine(root, mod.RelativePath));
        var relative = Path.GetRelativePath(root, source);
        if (Path.IsPathRooted(relative) || relative == ".." ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !IsIni(source))
        {
            throw new ArgumentException("文件必须是 Mods 目录下的 .ini 配置。");
        }

        var current = Describe(relative);
        if (!current.CanToggle)
        {
            throw new InvalidOperationException("上级模组目录已禁用，需先在文件管理器中启用该目录。");
        }

        EnsureNoLinks(source);
        var fileName = Path.GetFileName(source);
        if (current.Enabled == enabled)
        {
            return current;
        }

        var targetName = enabled ? RemovePrefix(fileName) : $"{DisabledPrefix}_{fileName}";
        if (string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(targetName)))
        {
            throw new InvalidOperationException("去除禁用前缀后没有有效文件名，请先手动重命名。");
        }

        var target = Path.Combine(Path.GetDirectoryName(source)!, targetName);
        if (Path.Exists(target))
        {
            throw new IOException($"目标已存在，未改动文件：{targetName}");
        }
        File.Move(source, target, overwrite: false);
        return Describe(Path.GetRelativePath(root, target));
    }

    private static string ResolveRoot(string directory)
    {
        directory = directory.Trim();
        if (!Path.IsPathFullyQualified(directory))
        {
            throw new ArgumentException("请选择 ZZMI 的 Mods 目录。");
        }

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!Path.GetFileName(root).Equals("Mods", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("请选择名为 Mods 的模组根目录。");
        }

        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException($"找不到 Mods 目录：{root}");
        }

        EnsureNoLinks(root);
        return root;
    }

    private static void EnsureNoLinks(string path)
    {
        for (string? current = path; current is not null; current = Path.GetDirectoryName(current))
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException($"不能通过符号链接或目录联接访问模组：{current}");
            }
        }
    }

    private static ModIni Describe(string relative)
    {
        var parts = relative.Split(Path.DirectorySeparatorChar);
        var fileName = parts[^1];
        var hasDisabledParent = parts.Take(parts.Length - 1).Any(IsDisabled);
        var name = parts.Length > 1 ? RemovePrefix(parts[0]) : Path.GetFileNameWithoutExtension(RemovePrefix(fileName));
        var tags = string.Join(" · ", Keywords.Where(keyword => relative.Contains(keyword, StringComparison.OrdinalIgnoreCase)));
        return new ModIni(name, relative, !hasDisabledParent && !IsDisabled(fileName), hasDisabledParent, tags);
    }

    private static string RemovePrefix(string name)
    {
        while (IsDisabled(name))
        {
            name = name[DisabledPrefix.Length..];
            if (name.StartsWith('_'))
            {
                name = name[1..];
            }
        }
        return name;
    }

    private static bool IsDisabled(string name) => name.StartsWith(DisabledPrefix, StringComparison.OrdinalIgnoreCase);

    private static bool IsIni(string file) =>
        Path.GetExtension(file).Equals(".ini", StringComparison.OrdinalIgnoreCase)
        && !RemovePrefix(Path.GetFileName(file)).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase);
}
