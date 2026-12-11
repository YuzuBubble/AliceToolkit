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

## 调频记录

1. 在游戏内打开一次调频历史页，再在「爱丽丝工具箱」的「调频记录」页选择「从游戏缓存同步」。工具从已保存的游戏路径定位最新的 `ZenlessZoneZero_Data\webCaches\…\Cache\Cache_Data\data_2`，复制到临时文件后只读解析。缓存被独占时，可关闭游戏后重试，或使用「手动粘贴调频记录 URL」。
2. 同步按四类频段依次分页，相邻请求至少间隔 425 毫秒。每个 UID 独立保存在 `%LocalAppData%\ZZZToolkit\Gacha\<UID>.json`，按记录 `id` 去重。调频链接和 `authkey` 不进入档案、导出文件或项目日志。
3. 从 UID 下拉框选择账号，再选择频段查看 S 级明细。尚无上一次可确认的 S 级记录时，以 `≥` 显示抽数下限。平均 S 间隔仅计两个已确认 S 级之间、且中间稀有度完整的区间。

### UIGF v4 交换格式

导入支持 `v4.0`、`v4.1` 和 `v4.2` 的 `nap`，可合并文件中所有绝区零 UID。导出当前 UID 为 `v4.2`，序列化前验证版本、UID、时区、语言、频段、日期和记录 ID。不同 `timezone` 的同 UID 记录会换算到本地档案的时区后再合并。

| 层级 | 必填字段 | 可选字段 |
| --- | --- | --- |
| 根对象 | `info`、`nap`（本工具导入绝区零档案所需） | 其他游戏段可存在，导入时跳过 |
| `info` | `export_timestamp`（Unix 秒）、`export_app`、`export_app_version`、`version` | |
| `nap[]` | `uid`（字符串或整数）、`timezone`（整数小时偏移）、`list` | `lang` |
| `nap[].list[]` | `gacha_type`、`item_id`、`time`、`id`（均为字符串） | `gacha_id`、`count`、`name`、`item_type`、`rank_type`（均为字符串） |

`gacha_type` 对应常驻 `1`、独家 `2`、音擎 `3`、邦布 `5`。`time` 使用对应 `timezone` 的 `yyyy-MM-dd HH:mm:ss` 本地时间格式，`id` 为 1 至 19 位数字串。缺失的可选稀有度不补造；统计面板会显示未知稀有度的记录数。 [UIGF v4.2 规范及 JSON Schema](https://uigf.org/zh/standards/uigf.html) · [UIGF 在线格式校验器](https://schema.uigf.org/)

## 开源仓库与许可证

### 构建与运行依赖

| 项目 | 许可证 | 在爱丽丝工具箱中的用途 |
| --- | --- | --- |
| [dotnet/wpf](https://github.com/dotnet/wpf) | [MIT](https://github.com/dotnet/wpf/blob/main/LICENSE.TXT) | .NET 8 的 WPF 桌面 UI、XAML、窗口和文件对话框 |
| [dotnet/runtime](https://github.com/dotnet/runtime) | [MIT](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) | .NET 8 基础库，包括 `System.Text.Json`、`HttpClient` 和文件流；并通过 NuGet 引入 `Microsoft.Extensions.DependencyInjection 8.0.1` |
| [CommunityToolkit/dotnet](https://github.com/CommunityToolkit/dotnet) | [MVVM NuGet 包为 MIT](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) | `CommunityToolkit.Mvvm 8.4.2` 提供属性通知、异步命令和取消命令 |
| [lepoco/wpfui](https://github.com/lepoco/wpfui) | [MIT](https://www.nuget.org/packages/WPF-UI/4.3.0) | `WPF-UI 4.3.0` 提供 Fluent 窗口、导航、卡片及主题资源 |

### 外部工具与实现参考

| 仓库 | 许可证 | 实际使用方式 |
| --- | --- | --- |
| [SpectrumQT/XXMI-Launcher](https://github.com/SpectrumQT/XXMI-Launcher) | [GPL-3.0](https://github.com/SpectrumQT/XXMI-Launcher/blob/main/LICENSE) | 第 1 步从独立进程调用用户自行安装的启动器，使用上游公开的 `--nogui --xxmi ZZMI` CLI |
| [leotorrez/ZZMI-Package](https://github.com/leotorrez/ZZMI-Package) | [GPL-3.0](https://github.com/leotorrez/ZZMI-Package/blob/main/LICENSE) | 查阅公开默认配置，确认 Mods 的 `DISABLED` 排除规则及 `F10` 重载键；ZZMI 由 XXMI 管理 |
| [SnapHutaoRemasteringProject/Snap.Hutao.Remastered](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered) | [MIT](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/blob/main/LICENSE) | 参考[高级启动器文档](https://snaphutaorp.org/zh/features/game-launcher)中的常用参数开关与自定义参数交互 |
| [Scighost/Starward](https://github.com/Scighost/Starward) | [MIT](https://github.com/Scighost/Starward/blob/main/LICENSE) | 核对绝区零国服和国际服调频接口、频段及 WebView 链接转换 |
| [earthjasonlin/zzz-signal-search-export](https://github.com/earthjasonlin/zzz-signal-search-export) | [MIT](https://github.com/earthjasonlin/zzz-signal-search-export/blob/main/LICENSE) | 核对绝区零 WebView 缓存目录、分页参数及服务器时区 |
| [UIGF-org/UIGF-org.github.io](https://github.com/UIGF-org/UIGF-org.github.io) | [MIT](https://github.com/UIGF-org/UIGF-org.github.io/blob/main/LICENSE) | 依据官方标准及 Schema 定义 `nap` 数据模型、导入校验和导出格式 |
| [ajv-validator/ajv-cli](https://github.com/ajv-validator/ajv-cli) | [MIT](https://github.com/ajv-validator/ajv-cli/blob/master/LICENSE) | 开发期间临时使用 5.0.0，以 UIGF 官方 JSON Schema 校验导出样本 |

爱丽丝工具箱的功能代码为独立实现，按本仓库的 [MIT 许可证](LICENSE) 发布。外部工具及参考项目由各自作者维护，仓库通过上述链接标注其用途和许可。

项目独立于游戏官方。开发约束见 [AGENTS.md](AGENTS.md)。
