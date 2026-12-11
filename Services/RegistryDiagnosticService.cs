using AliceToolkit.Models;
using Microsoft.Win32;

namespace AliceToolkit.Services;

public sealed class RegistryDiagnosticService : IRegistryDiagnosticService
{
    public RegistryDiagnostic Scan(NoteRegion region)
    {
        var path = region switch
        {
            NoteRegion.Mainland => @"Software\miHoYo\绝区零",
            NoteRegion.Overseas => @"Software\Cognosphere\Zenless Zone Zero",
            _ => throw new ArgumentOutOfRangeException(nameof(region))
        };
        var displayPath = @"HKEY_CURRENT_USER\" + path;
        using var key = Registry.CurrentUser.OpenSubKey(path, writable: false);
        if (key is null)
        {
            return new RegistryDiagnostic(displayPath, false, false, []);
        }

        var values = key.GetValueNames();
        var entries = values.Select(name => new RegistryEntryName(name.Length == 0 ? "（默认）" : name, "键值名"))
            .Concat(key.GetSubKeyNames().Select(name => new RegistryEntryName(name, "子项名")))
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var legacy = values.Any(name => name.StartsWith("MIHOYOSDK_ADL_PROD", StringComparison.OrdinalIgnoreCase));
        return new RegistryDiagnostic(displayPath, true, legacy, entries);
    }
}
