# 爱丽丝工具箱工程规范

- 产品中文名为「爱丽丝工具箱」，取名自《绝区零》角色爱丽丝。英文项目名、程序集和 C# 根命名空间使用 `AliceToolkit`。
- 默认使用简体中文。交付时提供所有涉及的源文件的完整可编译代码，禁止用省略或 TODO 占位替代实现。
- 技术栈为 .NET 8（`net8.0-windows`）、WPF、CommunityToolkit.Mvvm、WPF-UI 和 Microsoft.Extensions.DependencyInjection。
- 将数据模型放入 `Models/`，服务及接口放入 `Services/`，视图模型放入 `ViewModels/`，窗口及页面放入 `Views/` 和 `Views/Pages/`，通用辅助代码放入 `Helpers/`。
- 使用 System.Text.Json 在 `%LocalAppData%\ZZZToolkit\config.json` 存储本地配置。
- 禁止修改游戏主程序、核心库和本体资源，禁止编写内存注入和 DLL 注入代码。官服/B 服切换仅可按官方渠道包变更客户端的渠道配置和登录 SDK，并应在写入前完成校验和备份。视觉补丁功能只可通过调用外部 XXMI Launcher CLI 和管理 Mods 目录文件实现。
- 涉及米游社 DS 盐值、App 版本号等易变化的参数时，依据已核实资料建立可配置模型，并保留上游原始错误码。
- 每次重要变更及重要决定都在工作区根目录的 `memory/` 下写入 Markdown。上下文丢失时，先读取这些记录。除非任务需要，避免启动子代理。
