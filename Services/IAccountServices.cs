using AliceToolkit.Models;

namespace AliceToolkit.Services;

public interface IAccountProfileService
{
    AccountProfiles Load();
    LocalAccountProfile Save(Guid? id, NoteRegion region, string remark, string? uid);
    void Select(Guid id);
    void Remove(Guid id);
}

public interface IRegistryDiagnosticService
{
    RegistryDiagnostic Scan(NoteRegion region);
}
