using AliceToolkit.Models;

namespace AliceToolkit.Services.Notes;

public interface INoteCookieProtector
{
    string Protect(string cookie);
    string Unprotect(string ciphertext);
}

public interface INoteSettingsService
{
    NoteSettings Load();
    NoteAccount SaveAccount(Guid? id, NoteRegion region, string uid, string serverId, string? cookie);
    void SelectAccount(Guid id);
    void RemoveAccount(Guid id);
    void SaveParameters(NoteRegion region, NoteApiParameters parameters);
    void SaveReminder(NoteReminderSettings reminder);
}

public interface INoteApiClient
{
    Task<IReadOnlyList<OwnedAgent>> FetchAgentsAsync(NoteAccount account, NoteApiParameters settings, CancellationToken token);
    Task<NoteApiResult> FetchAsync(NoteAccount account, NoteApiParameters settings, CancellationToken cancellationToken);
}

public interface INoteNotifier
{
    void ShowThresholdReached(NoteEnergyState energy, int threshold, bool isMock);
}
