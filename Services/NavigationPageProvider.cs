using System.Windows.Controls;
using Wpf.Ui.Abstractions;

namespace AliceToolkit.Services;

internal sealed class NavigationPageProvider(IServiceProvider services) : INavigationViewPageProvider
{
    public object? GetPage(Type pageType) =>
        typeof(Page).IsAssignableFrom(pageType) ? services.GetService(pageType) : null;
}
