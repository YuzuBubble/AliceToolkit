using ZZZToolkit.Models;

namespace ZZZToolkit.Services;

public interface IConfigService
{
    AppConfig Load();
    void Save(AppConfig config);
}
