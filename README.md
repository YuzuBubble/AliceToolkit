# 爱丽丝工具箱

面向《绝区零》的开源、独立 Windows 桌面工具项目，名称取自游戏角色爱丽丝。项目采用 MIT 许可证。

## 构建和运行

在 Windows 上安装 .NET 8 SDK，然后在项目根目录执行以下命令。

```powershell
dotnet build
dotnet run --no-build
```

`AliceToolkit.csproj` 中的 NuGet 版本是构建基线。升级依赖时填写实际版本号并重新验证构建和桌面启动。

## 首页和外观

首页提供启动快捷入口、本地调频档案摘要和当前便笺预览。调频摘要读取已保存的档案，便笺预览沿用本次运行中已加载的数据。侧栏上部是首页和日常工具，下部是账号管理与设置。主要页面使用随窗口宽度切换单双列的卡片。

配色、侧栏宽度、页面留白和卡片圆角集中在 [Themes/Toolkit.xaml](Themes/Toolkit.xaml)。首页横幅采用兔耳徽记、花剑护手和红缎带，应用图标采用爱丽丝的头像。两幅素材均使用 ImageGen 生成，提示词和文件用途见 [Assets/README.md](Assets/README.md)。 [爱丽丝官方角色资料](https://zenless.hoyoverse.com/m/zh-tw/character?id=156728)

## 本地配置

应用从 `%LocalAppData%\ZZZToolkit\config.json` 读取设置。「保存设置」或「启动」会保存启动页的路径、模式和参数。正常关闭主窗口时保存窗口大小及最大化状态。主题默认值为 `dark`，也可设为 `light`。

## 启动与补丁

- 「纯净官方启动」直接运行所选的 `ZenlessZoneZero.exe`。「XXMI 静默注入启动」调用用户安装的 XXMI Launcher，并使用 XXMI 的 ZZMI 设置中的游戏路径。通过 XXMI 转发游戏参数需要 Launcher v2.4.6 或更新版本，并在 ZZMI 启动设置中选择 Direct。 [XXMI 启动文档](https://github.com/SpectrumQT/XXMI-Launcher/wiki/More-Start-Options) · [v2.4.6 发布记录](https://github.com/SpectrumQT/XXMI-Launcher/releases/tag/v2.4.6)
- 自动检测会检查已保存路径、Windows App Paths、XXMI 配置和常用游戏安装目录。自定义安装可用「浏览」指定路径。
- 列表每行对应一个 INI 文件，显示所属模组和相对路径。开关只修改文件名。若所在目录以 `DISABLED` 开头，该目录下的开关为只读。游戏运行期间变更后，请回到游戏按 ZZMI 默认键位 `F10` 重载。 [ZZMI 默认配置](https://github.com/leotorrez/ZZMI-Package/blob/main/ZZMI/d3dx.ini)

### 国服官服与 B 服切换

1. 在「启动与补丁」选择已安装的国服游戏主程序，退出游戏和它的启动器，再在「客户端渠道」选择官服或 B 服。「仅切换」应用目标渠道。「启动」在纯净启动模式下先应用目标渠道，再打开同目录的游戏。各渠道仍使用各自的登录入口。
2. 工具读取米哈游启动器的官服、B 服正式版本及主程序校验值，仅在两渠道版本和主程序一致时处理。B 服登录 SDK 从官方地址获取，校验下载包和逐文件清单后，只应用其中的渠道文件及 `config.ini` 的渠道字段。 [Starward 启动器接口实现](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/HoYoPlay/HoYoPlayClient.cs#L174)
3. 本地备份和未完成事务保存在 `%LocalAppData%\ZZZToolkit\ChannelSwitch`。写入失败时自动回滚。断电或进程中断后，保持游戏关闭，并点击「恢复中断切换」。检测到外部修改时会保留备份并提示原因。

使用 XXMI 时，可先「仅切换」，然后选择「按当前渠道启动」，让 XXMI 使用已切换的同一个目录。官方启动器更新或修复后，可用「刷新渠道」重新读取当前安装状态。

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

## 实时便笺

1. 在「便笺账号」中填写对应站点、UID 和 Server ID，粘贴自己的米游社或 HoYoLAB Cookie 后保存。账号可分别绑定和切换。Cookie 由 Windows DPAPI 的 `CurrentUser` 保护，配置文件只写入加密后的值。切换站点需重新粘贴对应站点的 Cookie。
2. 在「高级接口参数」选择区服，保存与所选接口匹配的 `x-rpc-app_version`、`x-rpc-client_type` 及签名参数。三个参数字段初始为空。DS2 对最终查询串计算 `MD5(salt=…&t=…&r=…&b=&q=…)`，界面还支持简单 DS 或按接口需要选择不发送 DS。
3. 点击「刷新便笺」获取电量、刮刮卡、录像店、活跃度和周赏金。原始 `retcode`、`message` 和 HTTP 状态显示在同一页。若服务端要求验证码，请在对应的官方页面完成验证再更新 Cookie。
4. 本地计时器每秒根据已读取的便笺推算电量，切换页面后仍会计时。启动工具箱后先刷新或加载数据，才能收到阈值提醒。游戏内消耗电量后再刷新可校正读数。 [电量恢复规则](https://www.icy-veins.com/zenless-zone-zero/battery-charge)

两区服的活动便笺接口提供了可识别的便笺响应，因此用作默认地址。高级参数也能切换到 App 便笺接口。

| 站点 | 默认活动便笺接口 | 可选 App 便笺接口 |
| --- | --- | --- |
| 米游社 | `https://api-takumi-record.mihoyo.com/event/game_record_zzz/api/zzz/note` | `https://api-takumi.mihoyo.com/game_record/app/zzz/api/note` |
| HoYoLAB | `https://sg-act-public-api.hoyolab.com/event/game_record_zzz/api/zzz/note` | `https://bbs-api-os.hoyolab.com/game_record/app/zzz/api/note` |

验收 Mock 时，启用提醒并应用 `220` 阈值，再点击「加载 Mock 测试数据」。示例电量从 `219 / 240` 开始，约 5 秒后跨过阈值并弹出一次提醒。Mock 使用与实时便笺同一套倒计时和提醒逻辑。

## 本地账号档案与启动设置

- 「账号管理」保存用户填写的备注、区服和可选 UID。选用档案只标记本地档案。使用「打开游戏登录入口」启动已配置的游戏，在对应区服的游戏客户端完成登录和切换。检测到游戏已运行时，页面提示在游戏内切换或关闭游戏后重新打开。 [HoYoverse 官方账号说明](https://support.hoyoverse.com/hc/en-us/articles/49686220120217-I-ve-recently-changed-my-device-and-I-ve-lost-my-game-progress-what-should-I-do)
- 「注册表诊断」按区服只读枚举指定注册表路径的子项名与键值名。传统 SDK 键值名缺失时会给出诊断提示。名称列表用于判断路径和客户端行为，无法确认登录身份。 [Microsoft 文档](https://learn.microsoft.com/dotnet/api/microsoft.win32.registrykey.opensubkey?view=net-8.0)
- 「设置」和「启动与补丁」使用同一份路径和默认启动模式。导出 JSON 包含已保存的游戏、XXMI、Mods 路径、默认模式和窗口选项。确认重置后会清空路径及启动参数，并恢复纯净官方启动。
- 本地运行日志按日写入 `%LocalAppData%\ZZZToolkit\Logs`。日志记录应用生命周期、操作名称和异常类型及 HRESULT。通过设置页的按钮可打开目录。

## 开源仓库与许可证

### 构建与运行依赖

| 项目 | 许可证 | 在爱丽丝工具箱中的用途 |
| --- | --- | --- |
| [dotnet/wpf](https://github.com/dotnet/wpf) | [MIT](https://github.com/dotnet/wpf/blob/main/LICENSE.TXT) | .NET 8 的 WPF 桌面 UI、XAML、窗口和文件对话框 |
| [dotnet/runtime](https://github.com/dotnet/runtime) | [MIT](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) | .NET 8 基础库，包括 `System.Text.Json`、`HttpClient` 和文件流；并通过 NuGet 引入 `Microsoft.Extensions.DependencyInjection 8.0.1` |
| [dotnet/runtime 中的 ProtectedData](https://github.com/dotnet/runtime/tree/main/src/libraries/System.Security.Cryptography.ProtectedData) | [MIT](https://www.nuget.org/packages/System.Security.Cryptography.ProtectedData/8.0.0) | `System.Security.Cryptography.ProtectedData 8.0.0` 接入 Windows DPAPI，用于按当前 Windows 用户加密便笺 Cookie |
| [CommunityToolkit/dotnet](https://github.com/CommunityToolkit/dotnet) | [MVVM NuGet 包为 MIT](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) | `CommunityToolkit.Mvvm 8.4.2` 提供属性通知、异步命令和取消命令 |
| [lepoco/wpfui](https://github.com/lepoco/wpfui) | [MIT](https://www.nuget.org/packages/WPF-UI/4.3.0) | `WPF-UI 4.3.0` 提供 Fluent 窗口、导航、卡片及主题资源 |

### 外部工具与实现参考

| 仓库 | 许可证 | 实际使用方式 |
| --- | --- | --- |
| [SpectrumQT/XXMI-Launcher](https://github.com/SpectrumQT/XXMI-Launcher) | [GPL-3.0](https://github.com/SpectrumQT/XXMI-Launcher/blob/main/LICENSE) | 第 1 步从独立进程调用用户自行安装的启动器，使用上游公开的 `--nogui --xxmi ZZMI` CLI |
| [leotorrez/ZZMI-Package](https://github.com/leotorrez/ZZMI-Package) | [GPL-3.0](https://github.com/leotorrez/ZZMI-Package/blob/main/LICENSE) | 查阅公开默认配置，确认 Mods 的 `DISABLED` 排除规则及 `F10` 重载键；ZZMI 由 XXMI 管理 |
| [SnapHutaoRemasteringProject/Snap.Hutao.Remastered](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered) | [MIT](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/blob/main/LICENSE) | 参考首页、侧栏、设置卡片、区服账号备注，以及启动前在同一目录处理渠道配置和 SDK 的流程。 [首页文档](https://snaphutaorp.org/zh/features/dashboard.html) · [启动器文档](https://snaphutaorp.org/zh/features/game-launcher.html) |
| [Scighost/Starward](https://github.com/Scighost/Starward) | [MIT](https://github.com/Scighost/Starward/blob/main/LICENSE) | 核对调频接口与频段，以及[国服](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/GameRecord/ZZZ/HyperionZZZClient.cs)、[国际服](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/GameRecord/ZZZ/HoyolabZZZClient.cs)的活动便笺路由和响应字段 |
| [earthjasonlin/zzz-signal-search-export](https://github.com/earthjasonlin/zzz-signal-search-export) | [MIT](https://github.com/earthjasonlin/zzz-signal-search-export/blob/main/LICENSE) | 核对绝区零 WebView 缓存目录、分页参数及服务器时区 |
| [UIGF-org/UIGF-org.github.io](https://github.com/UIGF-org/UIGF-org.github.io) | [MIT](https://github.com/UIGF-org/UIGF-org.github.io/blob/main/LICENSE) | 依据官方标准及 Schema 定义 `nap` 数据模型、导入校验和导出格式 |
| [UIGF-org/mihoyo-api-sdk](https://github.com/UIGF-org/mihoyo-api-sdk) | [MIT](https://github.com/UIGF-org/mihoyo-api-sdk/blob/main/LICENSE) | 核对 DS2 的签名输入、十进制随机数范围及简单签名的区别 |
| [seriaati/genshin.py](https://github.com/seriaati/genshin.py) | [MIT](https://github.com/seriaati/genshin.py/blob/master/LICENSE) | 交叉核对绝区零便笺的回满秒数、活跃度、周委托与刮刮卡状态 |
| [ajv-validator/ajv-cli](https://github.com/ajv-validator/ajv-cli) | [MIT](https://github.com/ajv-validator/ajv-cli/blob/master/LICENSE) | 开发期间临时使用 5.0.0，以 UIGF 官方 JSON Schema 校验导出样本 |

爱丽丝工具箱的功能代码为独立实现，按本仓库的 [MIT 许可证](LICENSE) 发布。外部工具及参考项目由各自作者维护，仓库通过上述链接标注其用途和许可。

项目独立于游戏官方。开发约束见 [AGENTS.md](AGENTS.md)。
