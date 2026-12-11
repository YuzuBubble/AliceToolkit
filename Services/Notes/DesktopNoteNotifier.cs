using System.Windows;
using AliceToolkit.Models;

namespace AliceToolkit.Services.Notes;

public sealed class DesktopNoteNotifier : INoteNotifier
{
    public void ShowThresholdReached(NoteEnergyState energy, int threshold, bool isMock)
    {
        var title = isMock ? "爱丽丝工具箱 · Mock 电量提醒" : "爱丽丝工具箱 · 电量提醒";
        var message = $"当前电量 {new NoteProgress(energy.Current, energy.Limit).Display}，已达到提醒阈值 {threshold}。";
        if (Application.Current?.MainWindow is { IsVisible: true, WindowState: not WindowState.Minimized } owner)
        {
            MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
