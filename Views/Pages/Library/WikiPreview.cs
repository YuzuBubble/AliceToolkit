using System.Windows;
using System.Windows.Controls;
using AliceToolkit.Services;
using AliceToolkit.Views.Controls;
using static AliceToolkit.Views.Pages.Library.UiKit;

namespace AliceToolkit.Views.Pages.Library;

internal static class WikiPreview
{
    private sealed record Entry(string File, string Name, string[] Aliases, string Rank);

    public static FrameworkElement AgentPage(PageContext context) => Build("agent", "代理人");
    public static FrameworkElement EnginePage(PageContext context) => Build("engine", "音擎");
    public static FrameworkElement EnemyPage(PageContext context) => Build("enemy", "敌人");

    private static FrameworkElement Build(string kind, string category)
    {
        var items = GameMediaCatalog.Catalog
            .Where(asset => asset.File.StartsWith($"icons/{kind}-", StringComparison.Ordinal))
            .GroupBy(asset => asset.File)
            .Select(group =>
            {
                var names = group.Select(x => x.Name).Distinct().OrderByDescending(name => name.Length).ToArray();
                var rank = System.IO.Path.GetFileName(group.First().Url).Split('_') switch
                {
                    ["Weapon", "S", ..] => "S",
                    ["Weapon", "A", ..] => "A",
                    ["Weapon", "B", ..] => "B",
                    _ => ""
                };
                return new Entry(group.Key, names[0], names, rank);
            }).ToArray();
        var ranks = items.Select(item => item.Rank).Where(rank => rank.Length != 0).Distinct().OrderDescending().ToArray();
        return MasterDetail.Build(new WikiSpec<Entry>
        {
            Title = category + "图鉴",
            Subtitle = $"共 {items.Length} 项",
            Source = items,
            Id = item => item.File,
            SearchPlaceholder = $"搜索{category}名称",
            SearchText = item => string.Join(" ", item.Aliases),
            Filters = ranks.Length == 0 ? [] :
                [new("稀有度", ["全部稀有度", .. ranks], (item, rank) => item.Rank == rank)],
            Sorts = [new("默认顺序", source => source), new("按名称", source => source.OrderBy(item => item.Name))],
            ListItem = item => Columns((Px(68), GameArt.Tile(item.Name, 56)),
                (Star(), Text(item.Name, 14, FontWeights.SemiBold, wrap: true)),
                (AutoLen, item.Rank.Length > 0 ? RankBadge(item.Rank) : new Border())),
            Detail = (item, _) =>
            {
                var image = GameArt.Tile(item.Name, 144);
                image.HorizontalAlignment = HorizontalAlignment.Center;
                var heading = Heading(item.Name, 22);
                heading.TextAlignment = TextAlignment.Center;
                var tags = HStack(8, Chip(category));
                if (item.Rank.Length > 0) tags.Children.Add(RankBadge(item.Rank));
                tags.HorizontalAlignment = HorizontalAlignment.Center;
                var content = VStack(16, image, heading, tags);
                if (item.Aliases.Length > 1)
                    content.Children.Add(Inset(Muted("别名  ·  " + string.Join("、", item.Aliases.Skip(1)), 13, true)));
                return Card(content, 28);
            }
        });
    }
}
