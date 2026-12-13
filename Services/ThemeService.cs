using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;

namespace AliceToolkit.Services;

/// <summary>同步工具箱和 WPF-UI 控件所使用的主题。</summary>
public static class ThemeService
{
    private static readonly (string Key, string Light, string Dark)[] Palette =
    {
        ("CanvasBrush",     "#F8FAFD", "#1B1E25"),
        ("SurfaceBrush",    "#FFFFFF", "#242830"),
        ("InsetBrush",      "#F0F3F8", "#2C313B"),
        ("TextBrush",       "#1A1F29", "#E7EAF0"),
        ("MutedBrush",      "#6A7385", "#97A0B0"),
        ("StrokeBrush",     "#E3E8F0", "#333A46"),
        ("AccentBrush",     "#2F6FEB", "#5E95F5"),
        ("SelectionBrush",  "#DCE6F6", "#2B3954"),
        ("ChromeBrush",     "#EAEFF6", "#14171C"),
        ("HoverBrush",      "#E1E8F2", "#262C37"),
        ("OnAccentBrush",   "#FFFFFF", "#FFFFFF"),
        ("GoldBrush",       "#C98A12", "#F2B84B"),
        ("GoldSoftBrush",   "#FFF5E0", "#3A3222"),
        ("PurpleBrush",     "#7C4DDB", "#B391FF"),
        ("PurpleSoftBrush", "#F3EEFF", "#30293F"),
        ("SuccessBrush",    "#1F9D63", "#4CC38A"),
        ("DangerBrush",     "#D64545", "#F07070"),
        ("ToastBrush",      "#262B35", "#E9ECF2"),
        ("ToastTextBrush",  "#FFFFFF", "#1A1F29"),
    };

    public static bool IsDark { get; private set; }

    public static event Action? Changed;

    public static void Apply(bool dark)
    {
        var theme = dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
        ApplicationThemeManager.Apply(theme, Wpf.Ui.Controls.WindowBackdropType.None, false);
        SetPalette(dark);
        var accent = (SolidColorBrush)Application.Current.Resources["AccentBrush"];
        ApplicationAccentColorManager.Apply(accent.Color, theme, false, false);
        IsDark = dark;
        Changed?.Invoke();
    }

    private static void SetPalette(bool dark)
    {
        var resources = Application.Current.Resources;
        foreach (var (key, light, darkHex) in Palette)
        {
            var brush = new SolidColorBrush(Parse(dark ? darkHex : light));
            brush.Freeze();
            resources[key] = brush;
        }
    }

    private static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}
