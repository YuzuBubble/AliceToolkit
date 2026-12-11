# 爱丽丝工具箱

面向《绝区零》的开源、独立 Windows 桌面工具项目，名称取自游戏角色爱丽丝。项目采用 MIT 许可证。

## 构建和运行

在 Windows 上安装 .NET 8 SDK，然后在项目根目录执行以下命令。

```powershell
dotnet build
dotnet run --no-build
```

`AliceToolkit.csproj` 中的 NuGet 版本是构建基线。升级依赖时填写实际版本号并重新验证构建和桌面启动。

## 本地配置

应用从 `%LocalAppData%\ZZZToolkit\config.json` 读取设置。「保存设置」或「启动」会保存启动页的路径、模式和参数。正常关闭主窗口时保存窗口大小及最大化状态。主题默认值为 `dark`，也可设为 `light`。

## 启动与补丁

- 「纯净官方启动」直接运行所选的 `ZenlessZoneZero.exe`。「XXMI 静默注入启动」调用用户安装的 XXMI Launcher，并使用 XXMI 的 ZZMI 设置中的游戏路径。通过 XXMI 转发游戏参数需要 Launcher v2.4.6 或更新版本，并在 ZZMI 启动设置中选择 Direct。 [XXMI 启动文档](https://github.com/SpectrumQT/XXMI-Launcher/wiki/More-Start-Options) · [v2.4.6 发布记录](https://github.com/SpectrumQT/XXMI-Launcher/releases/tag/v2.4.6)
- 自动检测会检查已保存路径、Windows App Paths、XXMI 配置和常用游戏安装目录。自定义安装可用「浏览」指定路径。
- 列表每行对应一个 INI 文件，显示所属模组和相对路径。开关只修改文件名。若所在目录以 `DISABLED` 开头，该目录下的开关为只读。游戏运行期间变更后，请回到游戏按 ZZMI 默认键位 `F10` 重载。 [ZZMI 默认配置](https://github.com/leotorrez/ZZMI-Package/blob/main/ZZMI/d3dx.ini)

## 上游参考

启动选项的交互参考了胡桃工具箱重制版。本模块独立编写，通过公开接口与用户安装的外部软件交互。 [胡桃工具箱重制版启动器文档](https://snaphutaorp.org/zh/features/game-launcher) · [XXMI Launcher 的 GPL-3.0 许可证](https://github.com/SpectrumQT/XXMI-Launcher/blob/main/LICENSE) · [ZZMI Package 的 GPL-3.0 许可证](https://github.com/leotorrez/ZZMI-Package/blob/main/LICENSE)

项目独立于游戏官方。开发约束见 [AGENTS.md](AGENTS.md)。
