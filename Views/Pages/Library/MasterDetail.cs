using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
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

internal static class MasterDetail
{
    public static FrameworkElement Build<T>(WikiSpec<T> spec) where T : class =>
        BuildCore(spec, false, null, null);

    internal static FrameworkElement BuildGallery<T>(WikiSpec<T> spec,
        FrameworkElement overview, string? emptyMessage) where T : class =>
        BuildCore(spec, true, overview, emptyMessage);

    private static FrameworkElement BuildCore<T>(WikiSpec<T> spec, bool gallery,
        FrameworkElement? overview, string? emptyMessage) where T : class
    {
        var handle = new WikiHandle();
        var selections = spec.Filters.Select(f => f.Options.FirstOrDefault() ?? "").ToArray();
        var combos = new List<ComboBox>();
        string query = "";
        string? forcedId = spec.InitialId;
        int sortIndex = 0;
        bool favoritesOnly = false, updating = true;
        CheckBox? favoriteBox = null;
        ComboBox? sortBox = null;

        var list = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(5, 2, 5, 10),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            SelectionMode = SelectionMode.Single
        };
        AutomationProperties.SetName(list, spec.Title);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
        ScrollViewer.SetCanContentScroll(list, !gallery);

        if (gallery)
        {
            var factory = new FrameworkElementFactory(typeof(WrapPanel));
            factory.SetValue(WrapPanel.OrientationProperty, Orientation.Horizontal);
            list.ItemsPanel = new ItemsPanelTemplate(factory);
            list.SizeChanged += (_, _) => ResizeCards();
        }
        else
        {
            VirtualizingPanel.SetIsVirtualizing(list, true);
            VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        }

        var count = UiKit.Muted("");
        count.VerticalAlignment = VerticalAlignment.Center;
        var detail = new ContentControl
        {
            Focusable = false,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };

        var tools = new List<UIElement>();
        Wpf.Ui.Controls.Button? reset = null;
        var search = UiKit.Search(spec.SearchPlaceholder, text =>
        {
            query = text.Trim();
            Refresh();
        }, gallery ? 218 : 204);
        AutomationProperties.SetName(search, spec.SearchPlaceholder);
        tools.Add(search);

        for (int i = 0; i < spec.Filters.Count; i++)
        {
            int index = i;
            var filter = spec.Filters[i];
            if (filter.Options.Length == 0) continue;
            var combo = UiKit.Combo(filter.Options, 0, value =>
            {
                selections[index] = value;
                Refresh();
            }, filter.Label.Contains("阵营") ? 144 : 116);
            combo.ToolTip = filter.Label;
            AutomationProperties.SetName(combo, filter.Label);
            combos.Add(combo);
            tools.Add(combo);
        }

        if (spec.Sorts.Count > 0)
        {
            var labels = spec.Sorts.Select(s => s.Label).ToList();
            sortBox = UiKit.Combo(labels, 0, value =>
            {
                sortIndex = Math.Max(0, labels.IndexOf(value));
                Refresh();
            }, 140);
            sortBox.ToolTip = "排序方式";
            AutomationProperties.SetName(sortBox, "排序方式");
            tools.Add(sortBox);
        }

        if (spec.Favorite != null)
        {
            favoriteBox = new CheckBox
            {
                Content = "仅收藏",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };
            favoriteBox.Click += (_, _) =>
            {
                favoritesOnly = favoriteBox.IsChecked == true;
                Refresh();
            };
            tools.Add(favoriteBox);
        }

        reset = UiKit.Btn("重置", null, () => Reset(null, true));
        reset.ToolTip = "清除搜索和筛选，恢复默认排序";
        tools.Add(reset);

        var heading = UiKit.Heading(gallery ? "代理人列表" : "图鉴目录", 14);
        var header = UiKit.Columns((UiKit.Star(), heading), (UiKit.AutoLen, count));
        header.Margin = new Thickness(15, 12, 15, 9);

        var left = new Grid();
        left.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        left.RowDefinitions.Add(new RowDefinition { Height = UiKit.Star() });
        left.Children.Add(header);
        Grid.SetRow(list, 1);
        left.Children.Add(list);

        var panel = new Border
        {
            Child = left,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(10, 0, 4, 10)
        };
        panel.SetResourceReference(Border.BackgroundProperty, UiKit.SurfaceKey);
        panel.SetResourceReference(Border.BorderBrushProperty, UiKit.StrokeKey);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition());
        body.ColumnDefinitions.Add(new ColumnDefinition());
        body.RowDefinitions.Add(new RowDefinition());
        body.RowDefinitions.Add(new RowDefinition());
        body.Children.Add(panel);
        body.Children.Add(detail);
        body.SizeChanged += (_, _) => Layout();
        body.Loaded += (_, _) => Layout();

        var root = new DockPanel { LastChildFill = true };
        if (overview != null)
        {
            DockPanel.SetDock(overview, Dock.Top);
            root.Children.Add(overview);
        }
        root.Children.Add(body);

        handle.Refresh = Refresh;
        handle.Select = id => Reset(id, false);
        list.SelectionChanged += OnSelectionChanged;
        updating = false;
        Layout();
        Refresh();
        var toolbar = new WrapPanel { Margin = new Thickness(10, 6, 10, 6) };
        if (!gallery) toolbar.Children.Add(UiKit.HStack(10, UiKit.Heading(spec.Title), UiKit.Muted(spec.Subtitle)));
        foreach (var tool in tools)
        {
            if (tool is FrameworkElement element) element.Margin = new Thickness(6, 3, 0, 3);
            toolbar.Children.Add(tool);
        }
        DockPanel.SetDock(toolbar, Dock.Top);
        root.Children.Insert(0, toolbar);
        return root;

        void Layout()
        {
            double width = body.ActualWidth;
            bool narrow = width > 0 && width < (gallery ? 740 : 660);
            body.ColumnDefinitions[0].Width = narrow || gallery
                ? UiKit.Star() : UiKit.Px(Math.Clamp(width * .32, 262, 350));
            body.ColumnDefinitions[1].Width = narrow ? UiKit.Px(0)
                : gallery ? UiKit.Px(Math.Clamp(width * .34, 300, 390)) : UiKit.Star();
            body.RowDefinitions[0].Height = narrow ? UiKit.Star(1.05) : UiKit.Star();
            body.RowDefinitions[1].Height = narrow ? UiKit.Star() : UiKit.Px(0);
            Grid.SetColumn(detail, narrow ? 0 : 1);
            Grid.SetRow(detail, narrow ? 1 : 0);
            panel.Margin = new Thickness(10, overview == null ? 8 : 0, narrow ? 10 : 4, 8);
        }

        void ResizeCards()
        {
            if (!gallery || list.ActualWidth < 1) return;
            double available = Math.Max(1, list.ActualWidth - 32);
            int columns = Math.Max(1, (int)(available / 158));
            double width = Math.Floor(available / columns);
            foreach (ListBoxItem item in list.Items)
                item.Width = width;
        }

        void Reset(string? id, bool resetSort)
        {
            updating = true;
            try
            {
                query = "";
                search.Text = "";
                foreach (var combo in combos) combo.SelectedIndex = 0;
                for (int i = 0; i < selections.Length; i++)
                    selections[i] = spec.Filters[i].Options.FirstOrDefault() ?? "";
                if (favoriteBox != null) favoriteBox.IsChecked = false;
                favoritesOnly = false;
                if (resetSort && sortBox != null)
                {
                    sortIndex = 0;
                    sortBox.SelectedIndex = 0;
                }
                forcedId = id;
            }
            finally { updating = false; }
            Refresh();
        }

        void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!updating && ReferenceEquals(e.OriginalSource, list)) ShowDetail();
        }

        void ShowDetail()
        {
            detail.Content = list.SelectedItem is ListBoxItem { Tag: T item }
                ? UiKit.Scroll(spec.Detail(item, handle))
                : UiKit.Empty(emptyMessage ?? "没有符合条件的条目，请调整搜索或筛选条件。");
        }

        void Refresh()
        {
            if (updating) return;
            updating = true;
            try
            {
                string? keep = forcedId ??
                    (list.SelectedItem is ListBoxItem { Tag: T old } ? spec.Id(old) : null);
                forcedId = null;
                IEnumerable<T> result = spec.Source;
                var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > 0)
                    result = result.Where(x => words.All(word =>
                        spec.SearchText(x).Contains(word, StringComparison.OrdinalIgnoreCase)));

                int active = 0;
                for (int i = 0; i < spec.Filters.Count; i++)
                {
                    var filter = spec.Filters[i];
                    string value = selections[i];
                    if (filter.Options.Length == 0 || value == filter.Options[0]) continue;
                    result = result.Where(x => filter.Match(x, value));
                    active++;
                }

                if (favoritesOnly && spec.Favorite != null)
                    result = result.Where(spec.Favorite);
                if (spec.Sorts.Count > 0)
                    result = spec.Sorts[sortIndex].Apply(result);

                var items = result.ToList();
                list.Items.Clear();
                ListBoxItem? selected = null;
                foreach (var item in items)
                {
                    var row = new ListBoxItem
                    {
                        Content = spec.ListItem(item),
                        Tag = item,
                        Padding = gallery ? new Thickness(4) : new Thickness(9, 7, 9, 7),
                        HorizontalContentAlignment = HorizontalAlignment.Stretch,
                        VerticalContentAlignment = VerticalAlignment.Stretch,
                        ToolTip = gallery ? null : spec.SearchText(item)
                    };
                    AutomationProperties.SetName(row, spec.SearchText(item));
                    list.Items.Add(row);
                    if (keep != null && spec.Id(item) == keep) selected = row;
                }

                ResizeCards();
                list.SelectedItem = selected ?? (list.Items.Count > 0 ? list.Items[0] : null);
                count.Text = $"{items.Count} / {spec.Source.Count} 项";
                count.ToolTip = $"当前显示 {items.Count} 项，共 {spec.Source.Count} 项";
                if (reset != null) reset.IsEnabled = query.Length > 0 || active > 0 || favoritesOnly || sortIndex != 0;
            }
            finally { updating = false; }

            ShowDetail();
            if (list.SelectedItem is ListBoxItem current)
                list.ScrollIntoView(current);
        }
    }
}
