namespace AliceToolkit.Services;

public sealed record MarketplacePlugin(string Id, string DisplayName, Version Version);

/// <summary>仅提供第三方插件目录。内置组件不参与统计，当前版本不注册市场实现。</summary>
public interface IPluginMarketplace
{
    Task<IReadOnlyList<MarketplacePlugin>> ListAsync(CancellationToken cancellationToken);
}
