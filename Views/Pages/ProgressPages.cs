using System.Windows;
using AliceToolkit.Views.Pages.Progress;

namespace AliceToolkit.Views.Pages;

/// <summary>
/// 候选功能原型页面工厂：成就管理、我的代理人、背包与驱动盘、养成计划、式舆防卫战、危局强袭战、零号空洞。
/// 全部使用本地样例数据，不访问网络、不读写文件、不需要登录。
/// </summary>
public static class ProgressPages
{
    public static IReadOnlyList<string> Routes { get; } =
        ["achievements", "agents", "inventory", "cultivation", "defense", "assault", "hollow"];

    public static FrameworkElement Create(string route, Action<string> navigate, Action<string> notify)
    {
        var ctx = new PageContext(navigate ?? (_ => { }), notify ?? (_ => { }));
        var key = (route ?? string.Empty).Trim().ToLowerInvariant();
        try
        {
            return key switch
            {
                "achievements" => ProgressPreview.AchievementPage(ctx),
                "agents" => ProgressPreview.AgentPage(ctx),
                "inventory" => ProgressPreview.InventoryPage(ctx),
                "cultivation" => ProgressPreview.CultivationPage(ctx),
                "defense" => ChallengePreview.Build(key, ctx),
                "assault" => ChallengePreview.Build(key, ctx),
                "hollow" => ChallengePreview.Build(key, ctx),
                _ => Kit.Unknown(key, ctx)
            };
        }
        catch (Exception ex)
        {
            return Kit.Failure(key, ex);
        }
    }
}
