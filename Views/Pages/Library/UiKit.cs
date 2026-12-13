using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using W = Wpf.Ui.Controls;

namespace AliceToolkit.Views.Pages.Library;

internal sealed record PageContext(Action<string> Navigate, Action<string> Notify);

internal static class UiKit
{
    public const string CanvasKey = "CanvasBrush";
    public const string SurfaceKey = "SurfaceBrush";
    public const string InsetKey = "InsetBrush";
    public const string TextKey = "TextBrush";
    public const string MutedKey = "MutedBrush";
    public const string StrokeKey = "StrokeBrush";
    public const string AccentKey = "AccentBrush";
    public const string SelectionKey = "SelectionBrush";

    private static readonly Color[] Palette =
    {
        Hex("#4C7BD9"), Hex("#2FA58E"), Hex("#D9814C"), Hex("#9A5BD6"),
        Hex("#D04F7A"), Hex("#3B98B8"), Hex("#7C8C2E"), Hex("#C9922E"),
    };

    private static readonly Dictionary<string, ImageSource?> AssetCache = new();

    // ---------- 颜色 ----------
    public static Color Hex(string value) => (Color)ColorConverter.ConvertFromString(value);

    public static SolidColorBrush Solid(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    public static SolidColorBrush Tint(Color c, byte alpha) => Solid(Color.FromArgb(alpha, c.R, c.G, c.B));

    public static Color PaletteColor(string seed)
    {
        int sum = 0;
        foreach (var ch in seed) sum += ch;
        return Palette[sum % Palette.Length];
    }

    public static Color AttrColor(string attribute) => attribute switch
    {
        "物理" => Hex("#C9922E"),
        "火" => Hex("#E0552F"),
        "冰" => Hex("#3AA6DE"),
        "电" => Hex("#3F6FE8"),
        "以太" => Hex("#C445B8"),
        _ => Hex("#6B7A90"),
    };

    public static Color RankColor(string rank) => rank switch
    {
        "S" => Hex("#E39B2D"),
        "A" => Hex("#9B5DE5"),
        "B" => Hex("#3D8BE0"),
        _ => Hex("#6B7A90"),
    };

    public static Color CategoryColor(string category) => category switch
    {
        "首领" => Hex("#C2413B"),
        "恶名" => Hex("#D9814C"),
        "精英" => Hex("#9A5BD6"),
        _ => Hex("#5D7189"),
    };

    public static Color StatusColor(string status) => status switch
    {
        "待处理" => Hex("#D9814C"),
        "处理中" => Hex("#3F6FE8"),
        "已解决" => Hex("#2FA58E"),
        _ => Hex("#6B7A90"),
    };

    private static Color Darken(Color c, double f) => Color.FromRgb((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f));

    // ---------- 文本 ----------
    public static TextBlock Text(string text, double size = 13, FontWeight? weight = null, string brushKey = TextKey, bool wrap = false)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight ?? FontWeights.Normal,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        return t;
    }

    public static TextBlock Muted(string text, double size = 12, bool wrap = false) => Text(text, size, null, MutedKey, wrap);

    public static TextBlock Heading(string text, double size = 15) => Text(text, size, FontWeights.SemiBold);

    public static TextBlock Label(string text)
    {
        var t = Muted(text, 12);
        t.Margin = new Thickness(0, 4, 0, 0);
        return t;
    }

    // ---------- 容器 ----------
    public static Border Card(UIElement? child, double padding = 16)
    {
        var b = new Border
        {
            Child = child,
            Padding = new Thickness(padding),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
        };
        b.SetResourceReference(Border.BackgroundProperty, SurfaceKey);
        b.SetResourceReference(Border.BorderBrushProperty, StrokeKey);
        return b;
    }

    public static Border Inset(UIElement? child, double padding = 10)
    {
        var b = new Border { Child = child, Padding = new Thickness(padding), CornerRadius = new CornerRadius(6) };
        b.SetResourceReference(Border.BackgroundProperty, InsetKey);
        return b;
    }

    public static Border Divider(double margin = 8)
    {
        var b = new Border { Height = 1, Margin = new Thickness(0, margin, 0, margin) };
        b.SetResourceReference(Border.BackgroundProperty, StrokeKey);
        return b;
    }

    public static StackPanel VStack(double gap, params UIElement[] children)
    {
        var s = new StackPanel();
        foreach (var c in children) AddV(s, c, gap);
        return s;
    }

    public static T AddV<T>(StackPanel s, T child, double gap) where T : UIElement
    {
        if (s.Children.Count > 0 && child is FrameworkElement fe)
            fe.Margin = new Thickness(fe.Margin.Left, fe.Margin.Top + gap, fe.Margin.Right, fe.Margin.Bottom);
        s.Children.Add(child);
        return child;
    }

    public static StackPanel HStack(double gap, params UIElement[] children)
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var c in children)
        {
            if (s.Children.Count > 0 && c is FrameworkElement fe)
                fe.Margin = new Thickness(fe.Margin.Left + gap, fe.Margin.Top, fe.Margin.Right, fe.Margin.Bottom);
            if (c is FrameworkElement f) f.VerticalAlignment = VerticalAlignment.Center;
            s.Children.Add(c);
        }
        return s;
    }

    public static WrapPanel Wrap(params UIElement[] children)
    {
        var w = new WrapPanel();
        foreach (var c in children)
        {
            if (c is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 6, 6);
            w.Children.Add(c);
        }
        return w;
    }

    public static GridLength Star(double v = 1) => new(v, GridUnitType.Star);
    public static GridLength Px(double v) => new(v);
    public static GridLength AutoLen => GridLength.Auto;

    public static Grid Columns(params (GridLength Width, UIElement Element)[] cols)
    {
        var g = new Grid();
        for (int i = 0; i < cols.Length; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = cols[i].Width });
            Grid.SetColumn(cols[i].Element, i);
            g.Children.Add(cols[i].Element);
        }
        return g;
    }

    public static ScrollViewer Scroll(UIElement content, double padding = 16) => new()
    {
        Content = content,
        Padding = new Thickness(padding),
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };

    // ---------- 标签 / 头像 ----------
    public static Border Chip(string text, Brush? fill = null, Brush? foreground = null)
    {
        var t = new TextBlock { Text = text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        if (foreground != null) t.Foreground = foreground;
        else t.SetResourceReference(TextBlock.ForegroundProperty, TextKey);
        var b = new Border
        {
            Child = t,
            Padding = new Thickness(8, 2, 8, 3),
            CornerRadius = new CornerRadius(10),
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (fill != null) b.Background = fill;
        else b.SetResourceReference(Border.BackgroundProperty, InsetKey);
        return b;
    }

    public static Border ColorChip(string text, Color c) => Chip(text, Tint(c, 0x22), Solid(c));
    public static Border AttrChip(string attribute) => ColorChip(attribute, AttrColor(attribute));

    public static Border RankBadge(string rank)
    {
        var c = RankColor(rank);
        var t = new TextBlock { Text = rank, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center };
        return new Border { Child = t, Background = Solid(c), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 1, 7, 2), VerticalAlignment = VerticalAlignment.Center };
    }

    public static Border Avatar(string label, Color color, double size, double? radius = null)
    {
        var g = new LinearGradientBrush(color, Darken(color, 0.62), 45);
        g.Freeze();
        var t = new TextBlock
        {
            Text = string.IsNullOrEmpty(label) ? "?" : label[..1],
            Foreground = Brushes.White,
            FontSize = Math.Max(11, size * 0.42),
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius ?? size / 4),
            Background = g,
            Child = t,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    // ---------- 资源图片 ----------
    public static ImageSource? Asset(string fileName)
    {
        if (AssetCache.TryGetValue(fileName, out var cached)) return cached;
        ImageSource? result = null;
        try
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.UriSource = new Uri($"pack://application:,,,/AliceToolkit;component/Assets/{fileName}", UriKind.Absolute);
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.EndInit();
            bi.Freeze();
            result = bi;
        }
        catch
        {
            result = null;
        }
        AssetCache[fileName] = result;
        return result;
    }

    public static FrameworkElement AssetImage(string fileName, double size)
    {
        var src = Asset(fileName);
        if (src == null) return Avatar("爱", Hex("#4C7BD9"), size);
        return new Image { Source = src, Width = size, Height = size, Stretch = Stretch.Uniform };
    }

    public static Border Banner(double height, UIElement? overlay)
    {
        var b = new Border { Height = height, CornerRadius = new CornerRadius(8), ClipToBounds = true };
        var src = Asset("AliceBanner.png");
        if (src != null) b.Background = new ImageBrush(src) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Center };
        else b.SetResourceReference(Border.BackgroundProperty, AccentKey);

        var shade = new LinearGradientBrush(Color.FromArgb(0xB0, 0x10, 0x18, 0x28), Color.FromArgb(0x00, 0x10, 0x18, 0x28), 0);
        shade.Freeze();
        b.Child = new Border { Background = shade, CornerRadius = new CornerRadius(8), Padding = new Thickness(20, 16, 20, 16), Child = overlay };
        return b;
    }

    public static TextBlock WhiteText(string text, double size, FontWeight? weight = null) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = weight ?? FontWeights.Normal,
        Foreground = Brushes.White,
        TextWrapping = TextWrapping.Wrap,
    };

    // ---------- 控件 ----------
    public static W.Button Btn(string text, W.SymbolRegular? icon, Action onClick, bool primary = false)
    {
        var b = new W.Button
        {
            Content = text,
            Padding = new Thickness(12, 5, 12, 6),
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (icon.HasValue) b.Icon = new W.SymbolIcon { Symbol = icon.Value };
        if (primary) b.Appearance = W.ControlAppearance.Primary;
        b.Click += (_, _) => onClick();
        return b;
    }

    public static W.Button IconBtn(W.SymbolRegular icon, string tip, Action onClick)
    {
        var b = new W.Button
        {
            Icon = new W.SymbolIcon { Symbol = icon },
            ToolTip = tip,
            Appearance = W.ControlAppearance.Transparent,
            Padding = new Thickness(8, 6, 8, 6),
            VerticalAlignment = VerticalAlignment.Center,
        };
        b.Click += (_, _) => onClick();
        return b;
    }

    public static W.TextBox Search(string placeholder, Action<string> changed, double width = 220)
    {
        var t = new W.TextBox
        {
            PlaceholderText = placeholder,
            Width = width,
            Icon = new W.SymbolIcon { Symbol = W.SymbolRegular.Search24 },
            VerticalAlignment = VerticalAlignment.Center,
        };
        t.TextChanged += (_, _) => changed(t.Text ?? "");
        return t;
    }

    public static W.TextBox Input(string placeholder, string text = "", bool readOnly = false)
    {
        return new W.TextBox { PlaceholderText = placeholder, Text = text, IsReadOnly = readOnly };
    }

    public static ComboBox Combo(IEnumerable<string> items, int selected, Action<string> changed, double width = 120)
    {
        var c = new ComboBox { Width = width, VerticalAlignment = VerticalAlignment.Center };
        foreach (var i in items) c.Items.Add(i);
        if (c.Items.Count > 0) c.SelectedIndex = Math.Clamp(selected, 0, c.Items.Count - 1);
        c.SelectionChanged += (_, _) =>
        {
            if (c.SelectedItem is string s) changed(s);
        };
        return c;
    }

    public static ComboBox ComboOf(IEnumerable<string> items, string current, Action<string> changed, double width = 160)
    {
        var list = new List<string>(items);
        return Combo(list, Math.Max(0, list.IndexOf(current)), changed, width);
    }

    public static W.ToggleSwitch Toggle(bool on, Action<bool> changed)
    {
        var t = new W.ToggleSwitch { IsChecked = on, VerticalAlignment = VerticalAlignment.Center };
        t.Click += (_, _) => changed(t.IsChecked == true);
        return t;
    }

    public static Grid LabeledSlider(string label, double min, double max, double value, Action<double> changed, Func<double, string>? format = null)
    {
        Func<double, string> fmt = format ?? (v => v.ToString("0"));
        var valueText = Text(fmt(value), 13, FontWeights.SemiBold);
        valueText.MinWidth = 64;
        valueText.TextAlignment = TextAlignment.Right;
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            IsSnapToTickEnabled = true,
            TickFrequency = 1,
            SmallChange = 1,
            LargeChange = 5,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 12, 0),
        };
        slider.ValueChanged += (_, e) =>
        {
            valueText.Text = fmt(e.NewValue);
            changed(e.NewValue);
        };
        return Columns((AutoLen, Muted(label, 13)), (Star(), slider), (AutoLen, valueText));
    }

    public static Grid KeyValues(IEnumerable<(string Key, string Value)> rows, double keyWidth = 96)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(keyWidth) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = Star() });
        int r = 0;
        foreach (var (k, v) in rows)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var kt = Muted(k, 13);
            kt.Margin = new Thickness(0, 4, 8, 4);
            kt.VerticalAlignment = VerticalAlignment.Top;
            var vt = Text(v, 13, wrap: true);
            vt.Margin = new Thickness(0, 4, 0, 4);
            Grid.SetRow(kt, r);
            Grid.SetRow(vt, r);
            Grid.SetColumn(vt, 1);
            g.Children.Add(kt);
            g.Children.Add(vt);
            r++;
        }
        return g;
    }

    public static UniformGrid StatTiles(int columns, IEnumerable<(string Label, TextBlock Value)> tiles)
    {
        var grid = new UniformGrid { Columns = columns };
        foreach (var (label, value) in tiles)
        {
            var tile = Inset(VStack(2, Muted(label), value), 12);
            tile.Margin = new Thickness(0, 0, 8, 8);
            grid.Children.Add(tile);
        }
        return grid;
    }

    public static Border Section(string title, UIElement content, UIElement? trailing = null)
    {
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10), LastChildFill = true };
        if (trailing != null)
        {
            DockPanel.SetDock(trailing, Dock.Right);
            head.Children.Add(trailing);
        }
        head.Children.Add(Heading(title));
        var card = Card(VStack(0, head, content));
        card.Margin = new Thickness(0, 12, 0, 0);
        return card;
    }

    public static Border SettingRow(W.SymbolRegular icon, string title, string description, UIElement? control)
    {
        var iconEl = new W.SymbolIcon { Symbol = icon, Margin = new Thickness(2, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        var texts = VStack(2, Text(title, 14), Muted(description, 12, wrap: true));
        texts.VerticalAlignment = VerticalAlignment.Center;
        Grid g;
        if (control is FrameworkElement fe)
        {
            fe.VerticalAlignment = VerticalAlignment.Center;
            fe.Margin = new Thickness(12, 0, 0, 0);
            g = Columns((AutoLen, iconEl), (Star(), texts), (AutoLen, fe));
        }
        else
        {
            g = Columns((AutoLen, iconEl), (Star(), texts));
        }
        var b = Inset(g, 14);
        b.Margin = new Thickness(0, 6, 0, 0);
        return b;
    }

    public static Border Notice(string message, W.SymbolRegular icon = W.SymbolRegular.Info24)
    {
        var dock = new DockPanel();
        var iconEl = new W.SymbolIcon { Symbol = icon, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top };
        DockPanel.SetDock(iconEl, Dock.Left);
        dock.Children.Add(iconEl);
        dock.Children.Add(Text(message, 12, wrap: true));
        var b = new Border { Child = dock, Padding = new Thickness(12, 8, 12, 8), CornerRadius = new CornerRadius(6) };
        b.SetResourceReference(Border.BackgroundProperty, SelectionKey);
        return b;
    }

    public static FrameworkElement Empty(string message)
    {
        var mark = AssetImage("AliceMark.png", 72);
        mark.Opacity = 0.45;
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        var text = Muted(message, 13, wrap: true);
        text.TextAlignment = TextAlignment.Center;
        text.MaxWidth = 320;
        var s = VStack(12, mark, text);
        s.HorizontalAlignment = HorizontalAlignment.Center;
        s.VerticalAlignment = VerticalAlignment.Center;
        s.Margin = new Thickness(24);
        return s;
    }

    public static Border Selectable(UIElement child, bool selected, Action onClick, double padding = 10)
    {
        var b = new Border
        {
            Child = child,
            Padding = new Thickness(padding),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, 0, 6),
        };
        if (selected)
        {
            b.SetResourceReference(Border.BackgroundProperty, SelectionKey);
            b.SetResourceReference(Border.BorderBrushProperty, AccentKey);
        }
        else
        {
            b.Background = Brushes.Transparent;
            b.BorderBrush = Brushes.Transparent;
        }
        b.MouseLeftButtonUp += (_, _) => onClick();
        return b;
    }

    public static void Later(TimeSpan delay, Action action)
    {
        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();
    }

    // ---------- 页面外壳：紧凑工具栏 + 白色画布 ----------
    public static Grid Shell(string title, string? subtitle, IEnumerable<UIElement> tools, UIElement body)
    {
        var root = new Grid();
        root.SetResourceReference(Panel.BackgroundProperty, CanvasKey);
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = Star() });

        var bar = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(16, 8, 12, 8), MinHeight = 52 };
        bar.SetResourceReference(Border.BorderBrushProperty, StrokeKey);
        bar.SetResourceReference(Border.BackgroundProperty, SurfaceKey);

        var dock = new DockPanel { LastChildFill = true };
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var tool in tools)
        {
            if (tool is FrameworkElement fe) fe.Margin = new Thickness(6, 0, 0, 0);
            right.Children.Add(tool);
        }
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(Text(title, 16, FontWeights.SemiBold));
        if (!string.IsNullOrEmpty(subtitle))
        {
            var sub = Muted(subtitle, 12);
            sub.Margin = new Thickness(12, 2, 12, 0);
            left.Children.Add(sub);
        }
        dock.Children.Add(left);
        bar.Child = dock;

        Grid.SetRow(bar, 0);
        root.Children.Add(bar);
        Grid.SetRow(body, 1);
        root.Children.Add(body);
        return root;
    }
}
