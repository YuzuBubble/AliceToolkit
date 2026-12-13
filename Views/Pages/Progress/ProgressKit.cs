using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ui = Wpf.Ui.Controls;

namespace AliceToolkit.Views.Pages.Progress;

internal sealed record PageContext(Action<string> Navigate, Action<string> Notify);

/// <summary>页面共用的紧凑型控件构建器，所有主题色均通过资源键动态引用。</summary>
internal static class Kit
{
    public static readonly Color Gold = Color.FromRgb(0xE3, 0x9E, 0x14);
    public static readonly Color Purple = Color.FromRgb(0x95, 0x5B, 0xDB);
    public static readonly Color Blue = Color.FromRgb(0x2F, 0x7B, 0xE6);
    public static readonly Color Green = Color.FromRgb(0x2E, 0x9E, 0x5A);
    public static readonly Color Red = Color.FromRgb(0xD9, 0x4A, 0x3D);
    public static readonly Color Teal = Color.FromRgb(0x1F, 0xA3, 0x9A);
    public static readonly Color Gray = Color.FromRgb(0x8A, 0x93, 0xA0);

    static readonly Dictionary<string, BitmapImage?> AssetCache = new();

    public static Color AttrColor(string attr) => attr switch
    {
        "物理" => Color.FromRgb(0xD3, 0x9C, 0x2A),
        "火" => Color.FromRgb(0xE5, 0x58, 0x2C),
        "冰" => Color.FromRgb(0x36, 0xA9, 0xDE),
        "电" => Color.FromRgb(0x3B, 0x6C, 0xE6),
        "以太" => Color.FromRgb(0xC4, 0x4C, 0xCE),
        _ => Gray
    };

    public static Color RankColor(char rank) => rank switch { 'S' => Gold, 'A' => Purple, _ => Blue };

    // ---------- 布局 ----------
    public static T M<T>(this T e, double l, double t, double r, double b) where T : FrameworkElement
    { e.Margin = new Thickness(l, t, r, b); return e; }

    public static T M<T>(this T e, double all) where T : FrameworkElement
    { e.Margin = new Thickness(all); return e; }

    public static T Left<T>(this T e) where T : FrameworkElement
    { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }

    public static T Tip<T>(this T e, string tip) where T : FrameworkElement
    { e.ToolTip = tip; return e; }

    public static GridLength Len(string s)
    {
        if (s == "Auto") return GridLength.Auto;
        if (s.EndsWith('*'))
            return new GridLength(s.Length == 1 ? 1 : double.Parse(s[..^1], CultureInfo.InvariantCulture), GridUnitType.Star);
        return new GridLength(double.Parse(s, CultureInfo.InvariantCulture));
    }

    public static Grid Cols(params string[] defs)
    {
        var g = new Grid();
        foreach (var d in defs) g.ColumnDefinitions.Add(new ColumnDefinition { Width = Len(d) });
        return g;
    }

    public static Grid Rows(params string[] defs)
    {
        var g = new Grid();
        foreach (var d in defs) g.RowDefinitions.Add(new RowDefinition { Height = Len(d) });
        return g;
    }

    public static Grid Put(this Grid g, UIElement e, int row, int col, int colSpan = 1)
    {
        if (row > 0)
            while (g.RowDefinitions.Count <= row) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(e, row);
        Grid.SetColumn(e, col);
        if (colSpan > 1) Grid.SetColumnSpan(e, colSpan);
        g.Children.Add(e);
        return g;
    }

    public static StackPanel H(params UIElement?[] items)
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var i in items) if (i != null) s.Children.Add(i);
        return s;
    }

    public static StackPanel V(params UIElement?[] items)
    {
        var s = new StackPanel();
        foreach (var i in items) if (i != null) s.Children.Add(i);
        return s;
    }

    public static ScrollViewer Scroll(UIElement content) => new()
    {
        Content = content,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        PanningMode = PanningMode.VerticalOnly
    };

    // ---------- 文本 ----------
    public static TextBlock Text(string text, double size = 13, FontWeight? weight = null, string brush = "TextBrush")
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight ?? FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static TextBlock Title(string text, double size = 14) => Text(text, size, FontWeights.SemiBold);
    public static TextBlock Muted(string text, double size = 12) => Text(text, size, null, "MutedBrush");
    public static TextBlock Label(string text) => Muted(text).M(0, 0, 6, 0);

    public static TextBlock Colored(string text, Color c, double size = 13, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = new SolidColorBrush(c),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static TextBlock Para(string text, double size = 12, string brush = "MutedBrush")
    {
        var t = Text(text, size, null, brush);
        t.TextWrapping = TextWrapping.Wrap;
        t.TextTrimming = TextTrimming.None;
        return t;
    }

    // ---------- 容器 ----------
    public static Border Card(UIElement? child, double pad = 12)
    {
        var b = new Border
        {
            Child = child,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(pad),
            BorderThickness = new Thickness(1)
        };
        b.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        b.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
        return b;
    }

    public static Border Inset(UIElement? child, double pad = 8)
    {
        var b = new Border { Child = child, CornerRadius = new CornerRadius(6), Padding = new Thickness(pad) };
        b.SetResourceReference(Border.BackgroundProperty, "InsetBrush");
        return b;
    }

    public static Border Divider(double space = 8)
    {
        var b = new Border { Height = 1, Margin = new Thickness(0, space, 0, space) };
        b.SetResourceReference(Border.BackgroundProperty, "StrokeBrush");
        return b;
    }

    public static Border VDivider()
    {
        var b = new Border { Width = 1, Height = 20, Margin = new Thickness(6, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        b.SetResourceReference(Border.BackgroundProperty, "StrokeBrush");
        return b;
    }

    public static Grid Section(string title, UIElement? right = null)
    {
        var g = Cols("*", "Auto");
        g.Put(Title(title, 13), 0, 0);
        if (right != null) g.Put(right, 0, 1);
        g.Margin = new Thickness(0, 0, 0, 8);
        return g;
    }

    // ---------- 交互控件 ----------
    public static Button Btn(string text, Action click, Ui.SymbolRegular? icon = null, bool accent = false)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        if (icon is { } sym)
            content.Children.Add(new Ui.SymbolIcon { Symbol = sym, FontSize = 15, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
        content.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        var b = new Button
        {
            Content = content,
            Padding = new Thickness(10, 4, 10, 5),
            Margin = new Thickness(0, 0, 6, 0),
            MinHeight = 30,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (accent)
        {
            b.SetResourceReference(Control.BackgroundProperty, "AccentBrush");
            b.Foreground = Brushes.White;
            content.SetValue(TextElement.ForegroundProperty, Brushes.White);
        }
        b.Click += (_, _) => click();
        return b;
    }

    public static Button Mini(string text, Action click)
    {
        var b = new Button
        {
            Content = text,
            MinWidth = 26,
            MinHeight = 24,
            Padding = new Thickness(6, 0, 6, 1),
            VerticalAlignment = VerticalAlignment.Center
        };
        b.Click += (_, _) => click();
        return b;
    }

    public static ComboBox Combo(IEnumerable<string> items, int selected, Action<int, string> changed, double width = 130)
    {
        var c = new ComboBox { Width = width, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        foreach (var i in items) c.Items.Add(i);
        c.SelectedIndex = Math.Clamp(selected, -1, c.Items.Count - 1);
        c.SelectionChanged += (_, _) =>
        {
            if (c.SelectedIndex >= 0 && c.SelectedItem is string s) changed(c.SelectedIndex, s);
        };
        return c;
    }

    public static Ui.TextBox Search(string placeholder, Action<string> changed, double width = 200, string initial = "")
    {
        var t = new Ui.TextBox
        {
            PlaceholderText = placeholder,
            Width = width,
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            ClearButtonEnabled = true,
            Icon = new Ui.SymbolIcon { Symbol = Ui.SymbolRegular.Search24 },
            Text = initial
        };
        t.TextChanged += (_, _) => changed(t.Text ?? string.Empty);
        return t;
    }

    public static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var c = new CheckBox { Content = text, IsChecked = value, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        c.Click += (_, _) => changed(c.IsChecked == true);
        return c;
    }

    // ---------- 标签与指示 ----------
    public static Border Pill(string text, Color color)
    {
        var t = new TextBlock { Text = text, FontSize = 11, Foreground = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center };
        return new Border
        {
            Child = t,
            Background = new SolidColorBrush(Color.FromArgb(0x24, color.R, color.G, color.B)),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(7, 1, 7, 2),
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    public static Border Tag(string text)
    {
        var b = new Border
        {
            Child = Muted(text, 11),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(7, 1, 7, 2),
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        b.SetResourceReference(Border.BackgroundProperty, "InsetBrush");
        return b;
    }

    public static Border RankBadge(char rank)
    {
        var c = RankColor(rank);
        return new Border
        {
            Background = new SolidColorBrush(c),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(5, 0, 5, 1),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = rank.ToString(), Foreground = Brushes.White, FontSize = 11, FontWeight = FontWeights.Bold }
        };
    }

    public static TextBlock Stars(int n, int max = 3, double size = 13)
    {
        var t = new TextBlock { FontSize = size, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < max; i++)
            t.Inlines.Add(new Run("★") { Foreground = new SolidColorBrush(i < n ? Gold : Color.FromArgb(0x50, 0x88, 0x88, 0x88)) });
        return t;
    }

    public static Border Avatar(string name, string attr, double size)
    {
        var c = AttrColor(attr);
        var dark = Color.FromRgb((byte)(c.R * 0.5), (byte)(c.G * 0.5), (byte)(c.B * 0.55));
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.22),
            Background = new LinearGradientBrush(c, dark, 45),
            Child = new TextBlock
            {
                Text = name.Length > 0 ? name[..1] : "?",
                Foreground = Brushes.White,
                FontSize = size * 0.42,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    public static FrameworkElement AgentChip(string? name, double size = 26)
    {
        if (name == null)
        {
            var empty = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.22), BorderThickness = new Thickness(1) };
            empty.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
            empty.SetResourceReference(Border.BackgroundProperty, "InsetBrush");
            return H(empty, Muted("空位").M(6, 0, 10, 0));
        }
        var a = AliceToolkit.Services.Samples.SampleStore.FindAgent(name);
        return H(Avatar(name, a?.Attribute ?? "", size), Text(name, 12).M(6, 0, 10, 0));
    }

    public static ProgressBar Bar(double value, double height = 4, Color? color = null)
    {
        var p = new ProgressBar
        {
            Minimum = 0,
            Maximum = 1,
            Value = Math.Clamp(value, 0, 1),
            Height = height,
            MinHeight = height,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (color is { } c) p.Foreground = new SolidColorBrush(c);
        else p.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
        p.SetResourceReference(Control.BackgroundProperty, "InsetBrush");
        return p;
    }

    /// <summary>可选中的列表行，选中时使用 SelectionBrush。</summary>
    public static Border Row(UIElement content, bool selected, Action onClick, Thickness? padding = null, double radius = 6, double gap = 2)
    {
        var b = new Border
        {
            Child = content,
            Padding = padding ?? new Thickness(10, 7, 10, 7),
            CornerRadius = new CornerRadius(radius),
            Margin = new Thickness(0, 0, 0, gap),
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent
        };
        if (selected) b.SetResourceReference(Border.BackgroundProperty, "SelectionBrush");
        else
        {
            b.MouseEnter += (_, _) => b.SetResourceReference(Border.BackgroundProperty, "InsetBrush");
            b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        }
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; onClick(); };
        return b;
    }

    public static Grid KV(string key, string value, bool strong = false)
    {
        var g = Cols("*", "Auto");
        g.Put(Muted(key), 0, 0);
        g.Put(strong ? Title(value, 13) : Text(value), 0, 1);
        g.Margin = new Thickness(0, 3, 0, 3);
        return g;
    }

    public static Border Stat(string label, string value, string? hint = null, Color? valueColor = null)
    {
        var v = valueColor is { } c ? Colored(value, c, 22, true) : Text(value, 22, FontWeights.SemiBold);
        return Card(V(Muted(label), v.M(0, 4, 0, 0), hint == null ? null : Muted(hint, 11).M(0, 2, 0, 0)), 12);
    }

    public static Border Header(string[] defs, params string[] labels)
    {
        var g = Cols(defs);
        for (int i = 0; i < labels.Length; i++) g.Put(Muted(labels[i], 11), 0, i);
        var b = new Border { Child = g, Padding = new Thickness(14, 6, 14, 6), BorderThickness = new Thickness(0, 1, 0, 1) };
        b.SetResourceReference(Border.BackgroundProperty, "InsetBrush");
        b.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
        return b;
    }

    public static FrameworkElement Empty(string text)
    {
        var v = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 28, 0, 28) };
        if (Asset("AliceMark.png", 56) is { } img)
        {
            img.Opacity = 0.45;
            v.Children.Add(img.M(0, 0, 0, 10));
        }
        var t = Muted(text);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        v.Children.Add(t);
        return v;
    }

    public static Image? Asset(string name, double height)
    {
        if (!AssetCache.TryGetValue(name, out var bmp))
        {
            try
            {
                bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri($"pack://application:,,,/AliceToolkit;component/Assets/{name}", UriKind.Absolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
            }
            catch
            {
                bmp = null;
            }
            AssetCache[name] = bmp;
        }
        return bmp == null ? null : new Image { Source = bmp, Height = height, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center };
    }

    public static int Step(int[] stops, int current, int dir)
    {
        if (dir > 0)
        {
            foreach (var s in stops) if (s > current) return s;
            return stops[^1];
        }
        for (int i = stops.Length - 1; i >= 0; i--) if (stops[i] < current) return stops[i];
        return stops[0];
    }

    public static string Time(int seconds) => TimeSpan.FromSeconds(seconds).ToString(@"m\:ss");

    /// <summary>在当前事件处理完成后再执行，避免在控件自身事件中替换控件。</summary>
    public static void Later(Action action) => Dispatcher.CurrentDispatcher.InvokeAsync(action, DispatcherPriority.Background);

    // ---------- 页面外壳 ----------
    public static Grid Shell(string title, string subtitle, UIElement? commands, UIElement? tabs, UIElement body)
    {
        var root = Rows("Auto", "Auto", "*");
        root.SetResourceReference(Panel.BackgroundProperty, "CanvasBrush");

        var header = Cols("Auto", "*", "Auto");
        header.Margin = new Thickness(16, 10, 12, tabs == null ? 4 : 2);
        header.MinHeight = 40;
        header.Put(H(Text(title, 18, FontWeights.SemiBold), Muted(subtitle).M(10, 3, 0, 0)), 0, 0);
        if (commands != null) header.Put(commands, 0, 2);
        root.Put(header, 0, 0);

        if (tabs != null)
        {
            var tb = new Border { Child = tabs, Margin = new Thickness(10, 0, 16, 0), BorderThickness = new Thickness(0, 0, 0, 1) };
            tb.SetResourceReference(Border.BorderBrushProperty, "StrokeBrush");
            root.Put(tb, 1, 0);
        }

        root.Put(new Border { Child = body, Margin = new Thickness(16, 10, 16, 16) }, 2, 0);
        return root;
    }

    public static FrameworkElement Unknown(string route, PageContext ctx)
    {
        var wrap = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (r, n) in new[] { ("achievements", "成就管理"), ("agents", "我的代理人"), ("inventory", "背包与驱动盘"), ("cultivation", "养成计划"), ("defense", "式舆防卫战"), ("assault", "危局强袭战"), ("hollow", "零号空洞") })
            wrap.Children.Add(Btn(n, () => ctx.Navigate(r)).M(0, 0, 6, 6));
        var v = V(Empty($"原型中没有路由「{route}」"), wrap);
        return Shell("页面未找到", route, null, null, Card(v));
    }

    public static FrameworkElement Failure(string route, Exception ex)
    {
        var v = V(Title("页面原型构建失败"), Para($"{route}: {ex.Message}").M(0, 6, 0, 0));
        return Shell("错误", route, null, null, Card(v));
    }
}

/// <summary>下划线样式的页面标签栏。</summary>
internal sealed class TabBar : StackPanel
{
    readonly List<(Border Box, TextBlock Label)> _items = new();
    public int Selected { get; private set; }
    public event Action<int>? Changed;

    public TabBar(int selected, params string[] names)
    {
        Orientation = Orientation.Horizontal;
        Selected = selected;
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var label = Kit.Text(names[i], 13);
            var box = new Border
            {
                Child = label,
                Padding = new Thickness(12, 7, 12, 7),
                BorderThickness = new Thickness(0, 0, 0, 2),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 2, -1)
            };
            box.MouseLeftButtonUp += (_, _) => Select(index);
            _items.Add((box, label));
            Children.Add(box);
        }
        Refresh();
    }

    public TabBar On(Action<int> handler) { Changed += handler; return this; }

    public void Select(int index)
    {
        if (index == Selected) return;
        Selected = index;
        Refresh();
        Changed?.Invoke(index);
    }

    void Refresh()
    {
        for (int i = 0; i < _items.Count; i++)
        {
            var (box, label) = _items[i];
            bool on = i == Selected;
            if (on) box.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            else box.BorderBrush = Brushes.Transparent;
            label.SetResourceReference(TextBlock.ForegroundProperty, on ? "TextBrush" : "MutedBrush");
            label.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }
}

/// <summary>胶囊式单选筛选器。</summary>
internal sealed class Chips : StackPanel
{
    readonly List<(Border Box, TextBlock Label)> _items = new();
    public int Selected { get; private set; }
    public event Action<int>? Changed;

    public Chips(int selected, params string[] names)
    {
        Orientation = Orientation.Horizontal;
        VerticalAlignment = VerticalAlignment.Center;
        Selected = selected;
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var label = Kit.Text(names[i], 12);
            var box = new Border
            {
                Child = label,
                Padding = new Thickness(10, 3, 10, 4),
                CornerRadius = new CornerRadius(13),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 4, 0),
                Cursor = Cursors.Hand
            };
            box.MouseLeftButtonUp += (_, _) =>
            {
                if (Selected == index) return;
                Selected = index;
                Refresh();
                Changed?.Invoke(index);
            };
            _items.Add((box, label));
            Children.Add(box);
        }
        Refresh();
    }

    public Chips On(Action<int> handler) { Changed += handler; return this; }

    void Refresh()
    {
        for (int i = 0; i < _items.Count; i++)
        {
            var (box, label) = _items[i];
            bool on = i == Selected;
            box.SetResourceReference(Border.BackgroundProperty, on ? "SelectionBrush" : "SurfaceBrush");
            box.SetResourceReference(Border.BorderBrushProperty, on ? "AccentBrush" : "StrokeBrush");
            label.SetResourceReference(TextBlock.ForegroundProperty, on ? "TextBrush" : "MutedBrush");
        }
    }
}
