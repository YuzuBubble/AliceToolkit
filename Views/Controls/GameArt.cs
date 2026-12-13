using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using AliceToolkit.Services;
using SymbolIcon = Wpf.Ui.Controls.SymbolIcon;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace AliceToolkit.Views.Controls;

internal static class GameArt
{
    public static FrameworkElement Tile(string name, double size, string? tooltip = null)
    {
        var container = new Border
        {
            Width = size,
            Height = size,
            ToolTip = tooltip ?? name,
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(container, name);
        container.Child = GameMediaCatalog.Icon(name) is { } bitmap
            ? new Image { Source = bitmap, Stretch = Stretch.Uniform }
            : new SymbolIcon
            {
                Symbol = SymbolRegular.Image24,
                FontSize = size * .55,
                Opacity = .65,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        return container;
    }

    public static Button Link(string name, double size, Action action)
    {
        var button = new Button
        {
            Content = Tile(name, size),
            Style = (Style)Application.Current.FindResource("GhostButton"),
            Padding = new Thickness(3),
            ToolTip = name
        };
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => action();
        return button;
    }

    public static ComboBox Select(IEnumerable<string> names, string selected, string label, Action<string> changed)
    {
        var combo = new ComboBox { Width = 82, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(combo, label);
        foreach (var name in names)
        {
            var item = new ComboBoxItem { Content = Tile(name, 32), Tag = name, ToolTip = name };
            AutomationProperties.SetName(item, name);
            combo.Items.Add(item);
            if (name == selected)
            {
                combo.SelectedItem = item;
                combo.ToolTip = name;
            }
        }
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is ComboBoxItem { Tag: string name })
            {
                combo.ToolTip = name;
                changed(name);
            }
        };
        return combo;
    }
}
