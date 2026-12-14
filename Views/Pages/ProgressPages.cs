using System.Windows;
using AliceToolkit.Views.Pages.Library;

namespace AliceToolkit.Views.Pages;

public static class ProgressPages
{
    private static readonly Dictionary<string, (string Title, string Empty)> Pages = new()
    {
        ["achievements"] = ("成就管理", "暂无成就记录"),
        ["inventory"] = ("仓库背包", "暂无物品记录"),
        ["cultivation"] = ("养成计划", "暂无养成计划"),
        ["defense"] = ("式舆防卫战", "暂无防卫战记录"),
        ["assault"] = ("危局强袭战", "暂无强袭战记录"),
        ["hollow"] = ("零号空洞", "暂无探索记录")
    };

    public static IReadOnlyList<string> Routes { get; } = Pages.Keys.ToArray();

    public static FrameworkElement Create(string route, Action<string> navigate, Action<string> notify)
    {
        var page = Pages[route];
        return UiKit.Shell(page.Title, "", [], UiKit.Empty(page.Empty));
    }
}
