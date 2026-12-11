using AliceToolkit.Models;

namespace AliceToolkit.Services;

public interface IModService
{
    IReadOnlyList<ModIni> Scan(string modsDirectory);
    ModIni SetEnabled(string modsDirectory, ModIni mod, bool enabled);
}
