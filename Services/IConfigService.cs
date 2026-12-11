using AliceToolkit.Models;

namespace AliceToolkit.Services;

public interface IConfigService
{
    AppConfig Load();
    void Save(AppConfig config);
}
