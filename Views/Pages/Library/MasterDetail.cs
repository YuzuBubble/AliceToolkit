using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AliceToolkit.Views.Pages.Library;

internal sealed record WikiFilter<T>(string Label, string[] Options, Func<T, string, bool> Match);

internal sealed record WikiSort<T>(string Label, Func<IEnumerable<T>, IEnumerable<T>> Apply);

internal sealed class WikiHandle
{
    public Action Refresh { get; set; } = static () => { };
    public Action<string> Select { get; set; } = static _ => { };
}

internal sealed class WikiSpec<T>
{
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required string SearchPlaceholder { get; init; }
    public required IReadOnlyList<T> Source { get; init; }
    public required Func<T, string> Id { get; init; }
    public required Func<T, string> SearchText { get; init; }
    public IReadOnlyList<WikiFilter<T>> Filters { get; init; } = Array.Empty<WikiFilter<T>>();
    public IReadOnlyList<WikiSort<T>> Sorts { get; init; } = Array.Empty<WikiSort<T>>();
    public Func<T, bool>? Favorite { get; init; }
    public required Func<T, FrameworkElement> ListItem { get; init; }
    public required Func<T, WikiHandle, FrameworkElement> Detail { get; init; }
    public string? InitialId { get; init; }
}

/// <summary>胡桃式资料页：顶部紧凑筛选工具栏、左侧可筛选列表、右侧资料详情。</summary>
internal static class MasterDetail
{
    public static FrameworkElement Build<T>(WikiSpec<T> spec) where T : class
    {
        var handle = new WikiHandle();
        string query = "";
        var selections = spec.Filters.Select(f => f.Options[0]).ToArray();
        int sortIndex = 0;
        bool favoritesOnly = false;
        string? forcedId = spec.InitialId;

        var list = new ListBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Padding = new Thickness(6, 2, 6, 8),
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        var count = UiKit.Muted("");
        var detailHost = new ContentControl { Focusable = false };

        // 工具栏
        var tools = new List<UIElement>();
        var search = UiKit.Search(spec.SearchPlaceholder, t => { query = t.Trim(); Refresh(); }, 200);
        tools.Add(search);

        var combos = new List<ComboBox>();
        for (int i = 0; i < spec.Filters.Count; i++)
        {
            int index = i;
            var f = spec.Filters[i];
            var combo = UiKit.Combo(f.Options, 0, v => { selections[index] = v; Refresh(); }, 118);
            combo.ToolTip = f.Label;
            combos.Add(combo);
            tools.Add(combo);
        }

        if (spec.Sorts.Count > 0)
        {
            var labels = spec.Sorts.Select(s => s.Label).ToList();
            tools.Add(UiKit.Combo(labels, 0, v => { sortIndex = Math.Max(0, labels.IndexOf(v)); Refresh(); }, 118));
        }

        CheckBox? favBox = null;
        if (spec.Favorite != null)
        {
            var fb = new CheckBox { Content = "仅收藏", VerticalAlignment = VerticalAlignment.Center };
            fb.Click += (_, _) => { favoritesOnly = fb.IsChecked == true; Refresh(); };
            favBox = fb;
            tools.Add(fb);
        }

        handle.Refresh = Refresh;
        handle.Select = id =>
        {
            foreach (var c in combos) c.SelectedIndex = 0;
            search.Text = "";
            if (favBox != null) favBox.IsChecked = false;
            favoritesOnly = false;
            forcedId = id;
            Refresh();
        };

        // 左侧列表
        var left = new Grid();
        left.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        left.RowDefinitions.Add(new RowDefinition { Height = UiKit.Star() });
        var head = new DockPanel { Margin = new Thickness(14, 10, 14, 6) };
        head.Children.Add(count);
        Grid.SetRow(head, 0);
        Grid.SetRow(list, 1);
        left.Children.Add(head);
        left.Children.Add(list);

        var leftBorder = new Border { Width = 296, BorderThickness = new Thickness(0, 0, 1, 0), Child = left };
        leftBorder.SetResourceReference(Border.BackgroundProperty, UiKit.SurfaceKey);
        leftBorder.SetResourceReference(Border.BorderBrushProperty, UiKit.StrokeKey);

        var body = UiKit.Columns((UiKit.AutoLen, leftBorder), (UiKit.Star(), detailHost));
        Refresh();
        return UiKit.Shell(spec.Title, spec.Subtitle, tools, body);

        void ShowDetail()
        {
            detailHost.Content = list.SelectedItem is ListBoxItem { Tag: T item }
                ? UiKit.Scroll(spec.Detail(item, handle))
                : UiKit.Empty("没有符合条件的条目，试试调整搜索或筛选。");
        }

        void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => ShowDetail();

        void Refresh()
        {
            string? keep = forcedId ?? (list.SelectedItem is ListBoxItem { Tag: T current } ? spec.Id(current) : null);
            forcedId = null;

            IEnumerable<T> q = spec.Source;
            if (query.Length > 0)
                q = q.Where(x => spec.SearchText(x).Contains(query, StringComparison.OrdinalIgnoreCase));
            for (int i = 0; i < spec.Filters.Count; i++)
            {
                var f = spec.Filters[i];
                var sel = selections[i];
                if (sel != f.Options[0]) q = q.Where(x => f.Match(x, sel));
            }
            if (favoritesOnly && spec.Favorite != null) q = q.Where(spec.Favorite);
            if (spec.Sorts.Count > 0) q = spec.Sorts[sortIndex].Apply(q);
            var items = q.ToList();

            list.SelectionChanged -= OnSelectionChanged;
            list.Items.Clear();
            ListBoxItem? toSelect = null;
            foreach (var x in items)
            {
                var li = new ListBoxItem { Content = spec.ListItem(x), Tag = x, Padding = new Thickness(8, 6, 8, 6) };
                list.Items.Add(li);
                if (keep != null && spec.Id(x) == keep) toSelect = li;
            }
            list.SelectedItem = toSelect ?? (list.Items.Count > 0 ? list.Items[0] : null);
            list.SelectionChanged += OnSelectionChanged;

            count.Text = $"共 {items.Count} / {spec.Source.Count} 项";
            ShowDetail();
            (list.SelectedItem as ListBoxItem)?.BringIntoView();
        }
    }
}
