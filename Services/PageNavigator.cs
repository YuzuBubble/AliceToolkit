namespace AliceToolkit.Services;

public sealed class PageNavigator
{
    public event Action<Type>? Requested;
    public event Action<string>? RouteRequested;

    public void Navigate(Type page) => Requested?.Invoke(page);
    public void Navigate(string route) => RouteRequested?.Invoke(route);
}
