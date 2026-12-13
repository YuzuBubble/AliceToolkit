using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AliceToolkit.Models;
using AliceToolkit.Services;
using AliceToolkit.Views.Controls;

namespace AliceToolkit.Views.Pages.Library;

internal static class AgentGallery
{
    public static FrameworkElement Build(IReadOnlyList<OwnedAgent> agents)
    {
        WikiFilter<OwnedAgent> Filter(string label, Func<OwnedAgent, string> get)
        {
            var options = agents.Select(get).Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct().OrderBy(x => x).Prepend($"全部{label}").ToArray();
            return new(label, options, (a, value) => get(a) == value);
        }

        var spec = new WikiSpec<OwnedAgent>
        {
            Title = "我的代理人",
            Subtitle = "查看已拥有的代理人、养成等级与影画进度",
            SearchPlaceholder = "搜索代理人、阵营、属性…",
            Source = agents,
            Id = a => a.Id.ToString(),
            SearchText = a => $"{a.Name} {a.Element} {a.Specialty} {a.Faction} {a.Rarity} {a.Id}",
            Filters = new[]
            {
                Filter("稀有度", a => a.Rarity),
                Filter("属性", a => a.Element),
                Filter("特性", a => a.Specialty),
                Filter("阵营", a => a.Faction)
            },
            Sorts = new WikiSort<OwnedAgent>[]
            {
                new("等级从高到低", q => q.OrderByDescending(a => a.Level)
                    .ThenByDescending(a => IsS(a)).ThenBy(a => a.Name)),
                new("等级从低到高", q => q.OrderBy(a => a.Level).ThenBy(a => a.Name)),
                new("稀有度优先", q => q.OrderByDescending(a => IsS(a))
                    .ThenByDescending(a => a.Level).ThenBy(a => a.Name)),
                new("影画从高到低", q => q.OrderByDescending(a => a.Rank)
                    .ThenByDescending(a => a.Level)),
                new("名称排序", q => q.OrderBy(a => a.Name)),
                new("阵营排序", q => q.OrderBy(a => a.Faction).ThenBy(a => a.Name))
            },
            ListItem = AgentCard,
            Detail = (a, _) => AgentDetail(a)
        };

        var overview = UiKit.StatTiles(4, new (string Label, TextBlock Value)[]
        {
            ("已拥有", UiKit.Heading(agents.Count.ToString(), 23)),
            ("S 级代理人", UiKit.Heading(agents.Count(IsS).ToString(), 23)),
            ("满级代理人", UiKit.Heading(agents.Count(a => a.Level >= 60).ToString(), 23)),
            ("满影画", UiKit.Heading(agents.Count(a => a.Rank >= 6).ToString(), 23))
        });
        overview.Margin = new Thickness(14, 10, 14, 12);

        return MasterDetail.BuildGallery(spec, overview,
            agents.Count == 0 ? "暂无代理人资料，请先同步当前账号的角色数据。" : null);
    }

    private static bool IsS(OwnedAgent a) =>
        a.Rarity?.Trim().StartsWith("S", StringComparison.OrdinalIgnoreCase) == true;

    private static string Value(string? text) => string.IsNullOrWhiteSpace(text) ? "未知" : text;

    private static Border Portrait(OwnedAgent a, double size)
    {
        var color = UiKit.RankColor(a.Rarity);
        var art = GameArt.Tile(a.Name, size, $"{a.Name} · {a.Rarity} 级");
        if (art is Border frame && GameMediaCatalog.TuningIcon(a.Id.ToString(), a.Name) is { } bitmap)
            frame.Child = new Image { Source = bitmap, Stretch = Stretch.Uniform };
        art.HorizontalAlignment = HorizontalAlignment.Center;

        var grid = new Grid { ClipToBounds = true };
        grid.Children.Add(art);

        var badge = UiKit.RankBadge(a.Rarity);
        badge.HorizontalAlignment = HorizontalAlignment.Left;
        badge.VerticalAlignment = VerticalAlignment.Top;
        badge.Margin = new Thickness(7);
        grid.Children.Add(badge);

        var rank = UiKit.Chip($"影画 {Math.Clamp(a.Rank, 0, 6)}",
            UiKit.Solid(Color.FromArgb(195, 24, 27, 34)), Brushes.White);
        rank.HorizontalAlignment = HorizontalAlignment.Right;
        rank.VerticalAlignment = VerticalAlignment.Bottom;
        rank.Margin = new Thickness(6);
        grid.Children.Add(rank);

        return new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = new LinearGradientBrush(
                Color.FromArgb(18, color.R, color.G, color.B),
                Color.FromArgb(82, color.R, color.G, color.B), 75),
            BorderBrush = UiKit.Tint(color, 100),
            BorderThickness = new Thickness(1),
            Child = grid
        };
    }

    private static FrameworkElement AgentCard(OwnedAgent a)
    {
        var name = UiKit.Heading(a.Name, 14);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.TextWrapping = TextWrapping.NoWrap;
        name.ToolTip = a.Name;

        var level = UiKit.Muted($"Lv. {a.Level}", 12);
        level.VerticalAlignment = VerticalAlignment.Center;
        level.Margin = new Thickness(5, 0, 0, 0);

        var category = UiKit.Muted($"{Value(a.Element)}  ·  {Value(a.Specialty)}");
        category.TextTrimming = TextTrimming.CharacterEllipsis;
        category.TextWrapping = TextWrapping.NoWrap;

        var content = UiKit.VStack(7,
            Portrait(a, 104),
            UiKit.Columns((UiKit.Star(), name), (UiKit.AutoLen, level)),
            category,
            Progress(a.Level, 60, UiKit.AttrColor(a.Element), 3));

        var card = UiKit.Card(content, 9);
        card.ToolTip = $"{a.Name}　Lv. {a.Level}\n{Value(a.Faction)}\n" +
            $"{Value(a.Element)} · {Value(a.Specialty)}　影画 {a.Rank}/6";
        return card;
    }

    private static FrameworkElement Progress(int value, int max, Color color, double height)
    {
        var ratio = Math.Clamp((double)value / max, 0, 1);
        var fill = new Border
        {
            Background = UiKit.Solid(color),
            CornerRadius = new CornerRadius(height / 2)
        };
        var track = UiKit.Columns((UiKit.Star(ratio), fill),
            (UiKit.Star(1 - ratio), new Border()));
        return new Border
        {
            Height = height,
            CornerRadius = new CornerRadius(height / 2),
            Background = UiKit.Tint(color, 38),
            Child = track
        };
    }

    private static FrameworkElement AgentDetail(OwnedAgent a)
    {
        var color = UiKit.AttrColor(a.Element);
        var title = UiKit.Heading(a.Name, 24);
        title.TextWrapping = TextWrapping.Wrap;

        var tags = UiKit.Wrap(
            UiKit.AttrChip(Value(a.Element)),
            UiKit.Chip(Value(a.Specialty)),
            UiKit.Chip($"{Value(a.Rarity)} 级"));

        var identity = UiKit.VStack(10,
            UiKit.Muted("代理人档案", 12),
            Portrait(a, 156),
            title,
            UiKit.Muted(Value(a.Faction), 13, true),
            tags);

        var levelHeader = UiKit.Columns(
            (UiKit.Star(), UiKit.Heading("代理人等级")),
            (UiKit.AutoLen, UiKit.Heading($"{a.Level} / 60", 16)));

        var rankHeader = UiKit.Columns(
            (UiKit.Star(), UiKit.Heading("影画进度")),
            (UiKit.AutoLen, UiKit.Heading($"{Math.Clamp(a.Rank, 0, 6)} / 6", 16)));

        var cinema = new Grid();
        for (int i = 0; i < 6; i++)
        {
            cinema.ColumnDefinitions.Add(new ColumnDefinition { Width = UiKit.Star() });
            bool active = i < a.Rank;
            var number = UiKit.Text($"{i + 1:00}", 12, FontWeights.SemiBold);
            number.HorizontalAlignment = HorizontalAlignment.Center;
            number.VerticalAlignment = VerticalAlignment.Center;
            var segment = new Border
            {
                Height = 34,
                Margin = new Thickness(2, 0, 2, 0),
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Background = UiKit.Tint(color, active ? (byte)58 : (byte)8),
                BorderBrush = UiKit.Tint(color, active ? (byte)155 : (byte)35),
                Opacity = active ? 1 : .52,
                ToolTip = $"第 {i + 1} 影画 · {(active ? "已解锁" : "未解锁")}",
                Child = number
            };
            Grid.SetColumn(segment, i);
            cinema.Children.Add(segment);
        }

        var development = UiKit.Card(UiKit.VStack(12,
            levelHeader,
            Progress(a.Level, 60, color, 6),
            UiKit.Divider(2),
            rankHeader,
            cinema,
            UiKit.Muted(a.Rank >= 6 ? "全部影画已解锁" : $"已解锁 {Math.Max(0, a.Rank)} 幅影画")));

        var profile = UiKit.Section("基础资料", UiKit.KeyValues(new (string, string)[]
        {
            ("稀有度", Value(a.Rarity)),
            ("属性", Value(a.Element)),
            ("特性", Value(a.Specialty)),
            ("所属阵营", Value(a.Faction)),
            ("代理人编号", a.Id.ToString())
        }, 82));

        return UiKit.VStack(14, UiKit.Card(identity, 14), development, profile);
    }
}
