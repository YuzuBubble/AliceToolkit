using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace AliceToolkit.Helpers;

internal static class ScrollBarBehavior
{
    public static void Install()
    {
        UIElement.OpacityProperty.OverrideMetadata(typeof(ScrollBar),
            new UIPropertyMetadata(SystemParameters.HighContrast ? 1d : 0d, null, (sender, _) =>
            {
                var bar = (ScrollBar)sender;
                return bar.IsMouseOver || bar.IsMouseCaptureWithin || SystemParameters.HighContrast ? 1d : 0d;
            }));
        foreach (var routedEvent in new[] { Mouse.MouseEnterEvent, Mouse.MouseLeaveEvent, Mouse.LostMouseCaptureEvent })
            EventManager.RegisterClassHandler(typeof(ScrollBar), routedEvent,
                new MouseEventHandler((sender, _) => ((ScrollBar)sender).CoerceValue(UIElement.OpacityProperty)), true);
    }
}
