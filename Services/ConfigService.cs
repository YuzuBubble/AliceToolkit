using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

public sealed class ConfigService : IConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter<AppTheme>(JsonNamingPolicy.CamelCase, false),
            new JsonStringEnumConverter<GameLaunchMode>(JsonNamingPolicy.CamelCase, false),
            new JsonStringEnumConverter<NoteRegion>(JsonNamingPolicy.CamelCase, false),
            new JsonStringEnumConverter<NoteSignatureMode>(JsonNamingPolicy.CamelCase, false),
            new JsonStringEnumConverter<NoteEndpoint>(JsonNamingPolicy.CamelCase, false)
        }
    };

    private readonly string configDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ZZZToolkit");

    public AppConfig Load()
    {
        var path = Path.Combine(configDirectory, "config.json");

        try
        {
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            return JsonSerializer.Deserialize<AppConfig>(file, JsonOptions)
                ?? throw new JsonException("配置文件必须包含 JSON 对象。");
        }
        catch (FileNotFoundException)
        {
            return new AppConfig();
        }
        catch (DirectoryNotFoundException)
        {
            return new AppConfig();
        }
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(configDirectory);
        var path = Path.Combine(configDirectory, "config.json");
        var temporaryPath = Path.Combine(configDirectory, $"config-{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(config, JsonOptions));
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (IOException)
            {
                // 清理失败时优先保留原始保存异常。
            }
            catch (UnauthorizedAccessException)
            {
                // 清理失败时优先保留原始保存异常。
            }

            throw;
        }
    }
}
