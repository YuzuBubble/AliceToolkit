namespace AliceToolkit.Services;

public interface IRuntimeLogService
{
    string DirectoryPath { get; }
    void OpenDirectory();
    void Write(string operation, Exception? error = null);
}
