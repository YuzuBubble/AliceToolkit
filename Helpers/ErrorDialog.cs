using System.Windows;

namespace AliceToolkit.Helpers;

internal static class ErrorDialog
{
    public static void Show(string title, Exception exception)
    {
        MessageBox.Show(
            exception.GetBaseException().Message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
