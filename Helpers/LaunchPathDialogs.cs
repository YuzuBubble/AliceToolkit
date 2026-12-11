using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace AliceToolkit.Helpers;

internal static class LaunchPathDialogs
{
    public static string? PickExecutable(Window? owner, string title, string fileName, string currentPath)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = $"{fileName}|{fileName}", CheckFileExists = true };
        if (File.Exists(currentPath))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(currentPath)!;
            dialog.FileName = Path.GetFileName(currentPath);
        }
        return Show(dialog, owner) ? dialog.FileName : null;
    }

    public static string? PickMods(Window? owner, string currentPath)
    {
        var dialog = new OpenFolderDialog { Title = "选择 ZZMI Mods 目录" };
        if (Directory.Exists(currentPath))
        {
            dialog.InitialDirectory = currentPath;
        }
        return Show(dialog, owner) ? dialog.FolderName : null;
    }

    private static bool Show(CommonDialog dialog, Window? owner) =>
        (owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) == true;
}
