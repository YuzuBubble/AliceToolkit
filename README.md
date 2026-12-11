# 爱丽丝工具箱

面向《绝区零》的开源、独立 Windows 桌面工具项目，名称取自游戏角色爱丽丝。第 0 步包含 Fluent 暗色导航壳、五个空白入口和本地配置读写。项目采用 MIT 许可证。

## 构建和运行

在 Windows 上安装 .NET 8 SDK，然后在项目根目录执行以下命令。

```powershell
dotnet build
dotnet run --no-build
```

`AliceToolkit.csproj` 中的 NuGet 版本是构建基线。升级依赖时填写实际版本号并重新验证构建和桌面启动。

## 本地配置

启动时从 `%LocalAppData%\ZZZToolkit\config.json` 读取设置。正常关闭窗口时写入窗口大小及最大化状态。配置包含游戏和 XXMI 可执行文件路径、各自的参数列表及应用主题。主题默认值为 `dark`，也可设为 `light`。

未来的视觉补丁功能仅调用用户自行安装的外部 XXMI Launcher CLI，并管理 Mods 目录。项目独立于游戏官方。开发约束见 [AGENTS.md](AGENTS.md)。
