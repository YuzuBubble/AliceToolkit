using System;
using System.Collections.Generic;
using System.Windows;
using AliceToolkit.Views.Pages.Library;

namespace AliceToolkit.Views.Pages;

public static class LibraryPages
{
    public static IReadOnlyList<string> Routes { get; } = new[]
    {
        "agentWiki", "engineWiki", "enemyWiki", "plugins", "passport", "feedback",
    };

    public static FrameworkElement Create(string route, Action<string> navigate, Action<string> notify)
    {
        ArgumentNullException.ThrowIfNull(navigate);
        ArgumentNullException.ThrowIfNull(notify);
        var ctx = new PageContext(navigate, notify);

        return route switch
        {
            "agentWiki" => WikiPreview.AgentPage(ctx),
            "engineWiki" => WikiPreview.EnginePage(ctx),
            "enemyWiki" => WikiPreview.EnemyPage(ctx),
            "plugins" => UtilityPreview.PluginsPage(ctx),
            "passport" => UtilityPreview.PassportPage(ctx),
            "feedback" => UtilityPreview.FeedbackPage(ctx),
            _ => UiKit.Shell("未找到页面", route, Array.Empty<UIElement>(), UiKit.Empty($"未知路由：{route}")),
        };
    }
}
