# 爱丽丝工具箱

面向《绝区零》的开源、独立 Windows 桌面工具项目，名称取自游戏角色爱丽丝。项目采用 MIT 许可证。

## 首次使用

1. 在「设置」检测或选择游戏主程序，保存后在「游戏启动」确认服务器。官服和 B 服支持同目录切换，国际服需要独立安装。
2. 在「账号管理」登录米游社或 HoYoLAB 并绑定角色。登录后可分别刷新「实时便笺」与「我的代理人」。若遇到 `10041`，请查看[战绩验证与调频异常](#战绩验证与调频异常)。
3. 国服用户可在「调频记录」选择角色并点击「同步米游社逐抽」。长期统计仅供查看，逐抽记录才会合并进本地档案。更换电脑时请分别导出 [UIGF 调频记录](#uigf-v4-交换格式)和[设置与账号](#设置与账号迁移)。
4. 使用[反馈中心](#反馈中心)提交问题前，请移除截图或日志中的 Cookie、调频链接、UID 等个人信息。

## 构建和运行

在 Windows 上安装 .NET 8 SDK，然后在项目根目录执行以下命令。

```powershell
dotnet build
dotnet run --no-build
```

`AliceToolkit.csproj` 中的 NuGet 版本是构建基线。升级依赖时填写实际版本号并重新验证构建和桌面启动。

游戏原图由本地素材缓存提供。需要显示完整的公告封面、侧栏和图鉴图标时，在运行 `dotnet build` 前执行 `pwsh -File .\Assets\GameMedia\Restore-GameMedia.ps1`。脚本直接从素材来源下载并验证 SHA-256，构建后程序离线读取图片。 [游戏素材说明](Assets/GameMedia/README.md)

内置站点登录窗口使用 Windows 的 Microsoft Edge WebView2 运行时。 [Microsoft WebView2 运行时](https://developer.microsoft.com/microsoft-edge/webview2/)

## 首页和外观

新版界面已接入正式项目。首页卡片读取已有的启动配置、游戏运行状态、本地账号档案、调频档案和本次运行的便笺数据。「我的代理人」从官方战绩读取。成就、仓库、养成和周期挑战暂时显示空状态。滚动条默认隐藏，鼠标移到条上或拖动时显示，高对比度模式保留可见滚动条。通行证和插件已从侧栏及搜索隐藏，保留原页面代码和未注册的第三方插件市场接口。内置组件不计入插件。侧栏使用《绝区零》图标，账号管理与设置使用通用图标。标题栏可切换主题并搜索入口。

主要样式见 `Themes/Shell.xaml` 和 `Themes/Toolkit.xaml`。公告使用国服官方快照，角色、音擎及道具图标随应用离线加载。爱丽丝头像和横幅的生成记录，以及公告封面、游戏图标的来源分别见素材说明。 [主题素材](Assets/README.md) · [游戏素材来源](Assets/GameMedia/README.md)

## 本地配置

应用从 `%LocalAppData%\ZZZToolkit\config.json` 读取设置。「保存设置」或「启动」会保存启动配置。标题栏切换主题时保存所选主题。正常关闭主窗口时保存窗口大小及最大化状态。新配置默认浅色。

## 启动与补丁

- 「纯净官方启动」直接运行所选的 `ZenlessZoneZero.exe`。「启用视觉补丁」调用用户安装的 XXMI Launcher，并使用 XXMI 的 ZZMI 设置中的游戏路径。通过 XXMI 转发游戏参数需要 Launcher v2.4.6 或更新版本，并在 ZZMI 启动设置中选择 Direct。 [XXMI 启动文档](https://github.com/SpectrumQT/XXMI-Launcher/wiki/More-Start-Options) · [v2.4.6 发布记录](https://github.com/SpectrumQT/XXMI-Launcher/releases/tag/v2.4.6)
- 在「设置」选择游戏主程序或使用自动检测。视觉补丁页保留组件状态和补丁开关。自动检测沿用有效的已保存路径，并支持随包的 `Tools/XXMI/Resources/Bin/XXMI Launcher.exe`，其默认 Mods 位于 `Tools/XXMI/ZZMI/Mods`。正式分发便携版时应随所选版本提供对应许可证和源码信息。源码仓库不包含 XXMI 可执行文件。 [XXMI 便携版与 GPLv3 许可](https://github.com/SpectrumQT/XXMI-Launcher)
- 列表每行对应一个 INI 文件，显示所属模组和相对路径。开关只修改文件名。若所在目录以 `DISABLED` 开头，该目录下的开关为只读。游戏运行期间变更后，请回到游戏按 ZZMI 默认键位 `F10` 重载。 [ZZMI 默认配置](https://github.com/leotorrez/ZZMI-Package/blob/main/ZZMI/d3dx.ini)

### 国服官服与 B 服切换

1. 在「设置」选择已安装的国服游戏主程序。退出游戏和它的启动器后，打开「游戏启动」并选择官服或 B 服。「切换」应用目标渠道。「启动游戏」在纯净启动模式下先应用目标渠道，再打开同目录的游戏。各渠道使用各自的登录入口。
2. 工具读取米哈游启动器的官服、B 服正式版本及主程序校验值，仅在两渠道版本和主程序一致时处理。B 服登录 SDK 从官方地址获取，校验下载包和逐文件清单后，只应用其中的渠道文件及 `config.ini` 的渠道字段。 [Starward 启动器接口实现](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/HoYoPlay/HoYoPlayClient.cs#L174)
3. 本地备份和未完成事务保存在 `%LocalAppData%\ZZZToolkit\ChannelSwitch`。写入失败时自动回滚。断电或进程中断后，保持游戏关闭，并点击「恢复中断切换」。检测到外部修改时会保留备份并提示原因。

使用 XXMI 时，可先「切换」，然后选择「按当前渠道启动」，让 XXMI 使用已切换的同一个目录。官方启动器更新或修复后，可用「刷新渠道」重新读取当前安装状态。

## 反馈中心

反馈中心从 [GitHub Issues](https://github.com/YuzuBubble/AliceToolkit/issues) 读取最近更新的 50 个条目并过滤拉取请求。可手动刷新，点击「新建反馈」或「查看与回复」在浏览器中完成操作。无需在工具箱保存 GitHub 令牌。接口参考 [GitHub REST API](https://docs.github.com/en/rest/issues/issues#list-repository-issues)。

## 调频记录

「总览」默认并排显示独家、音擎和常驻频段，可展开全部六个频段。历史和出货明细沿用本地 UID 档案。已收录角色和物品优先显示本地图标。以 `≥` 标记只能确认下限的抽数，平均 S 间隔仅计两个已确认 S 级之间、且中间稀有度完整的区间。 [胡桃重制版祈愿记录](https://snaphutaorp.org/zh/features/wish-export)

1. **米游社战绩逐抽**。在「账号管理」登录米游社并绑定国服角色，回到「调频记录」选择角色并点击「同步米游社逐抽」。沿用本地 DPAPI 保护的 Cookie，通过国服 `gacha_record` 读取服务端仍提供的逐抽历史。`x-rpc-app_version` 沿用实时便笺的国服高级接口参数，留空时采用与便笺一致的参考版本。战绩功能上线时公布的范围为六个月，实际返回范围由米游社决定。 [Starward 接口](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/GameRecord/ZZZ/HyperionZZZClient.cs) · [战绩功能公告](https://news.17173.com/content/11282025/214542731.shtml)
2. **米游社长期统计**。点击「读取长期统计」，查看官方调频工具提供的跨版本总抽数、垫抽、距保底最多还需的抽数和 S 级明细。长期统计在本次运行中查看。A、B 级逐抽明细需使用战绩、游戏记录或已有 UIGF 档案。 [《绝区零》官方工具公告](https://zzz.mihoyo.com/news/167401) · [MOPELotus 接口参考](https://github.com/MOPELotus/Lotus-ReFactor/blob/main/services/zzzGacha/tuningStats.js)
3. **游戏缓存或手动链接**。在游戏内打开调频历史后点击「同步游戏缓存」。工具从已保存的游戏路径定位最新的 `ZenlessZoneZero_Data\webCaches\…\Cache\Cache_Data\data_2`，复制到临时文件后只读解析。缓存被独占时可关闭游戏后重试，也可在「手动链接」粘贴游戏生成的完整链接。

逐抽同步按频段分页，同一来源的相邻请求间隔约 425 毫秒。每个 UID 的逐抽档案独立保存在 `%LocalAppData%\ZZZToolkit\Gacha\<UID>.json`，按 UID 和数字记录 ID 去重。同 ID、物品和频段相符时保留原时间并补齐缺失字段，物品或频段冲突时保留原记录、显示冲突数量并继续合并其他新记录。同秒不同 ID 的十连会分别保留。参考 [Starward 的绝区零写入实现](https://github.com/Scighost/Starward/blob/ae5fcf9759289d86950ec486cf0daeb9a73616cc/src/Starward/Features/Gacha/ZZZGachaService.cs#L322)。Cookie、调频链接和 `authkey` 不写入档案、导出文件或项目日志。

### UIGF v4 交换格式

导入支持 `v4.0`、`v4.1` 和 `v4.2` 的 `nap`，可合并文件中所有绝区零 UID。导出当前 UID 的标准频段为 `v4.2`，并提示保留在本地的独家重映 `102` 和音擎回响 `103` 的记录数。不同 `timezone` 的同 UID 记录会换算到本地档案的时区后再合并。

| 层级 | 必填字段 | 可选字段 |
| --- | --- | --- |
| 根对象 | `info`、`nap`（本工具导入绝区零档案所需） | 其他游戏段可存在，导入时跳过 |
| `info` | `export_timestamp`（Unix 秒）、`export_app`、`export_app_version`、`version` | |
| `nap[]` | `uid`（字符串或整数）、`timezone`（整数小时偏移）、`list` | `lang` |
| `nap[].list[]` | `gacha_type`、`item_id`、`time`、`id`（均为字符串） | `gacha_id`、`count`、`name`、`item_type`、`rank_type`（均为字符串） |

`gacha_type` 对应常驻 `1`、独家 `2`、音擎 `3`、邦布 `5`。`time` 使用对应 `timezone` 的 `yyyy-MM-dd HH:mm:ss` 本地时间格式，`id` 为 1 至 19 位数字串。缺失的可选稀有度不补造；统计面板会显示未知稀有度的记录数。 [UIGF v4.2 规范及 JSON Schema](https://uigf.org/zh/standards/uigf.html) · [UIGF 在线格式校验器](https://schema.uigf.org/)

## 我的代理人和图鉴

在「账号管理」绑定米游社或 HoYoLAB，打开「我的代理人」，选择 UID 并点「同步战绩」。通过官方活动接口 `avatar/basic` 加载当前账号已拥有的代理人，支持属性、稀有度、特性、阵营和关键词筛选。角色信息在内存中显示，切换账号后清空。图片优先从本地素材按名称和 ID 匹配，缺图时使用占位图标。参考 MIT 项目 genshin.py 的[请求路径](https://github.com/seriaati/genshin.py/blob/e5b25630a75e0125413ffe528020f1c0d1feb338/genshin/client/components/chronicle/zzz.py#L195)及[角色字段](https://github.com/seriaati/genshin.py/blob/e5b25630a75e0125413ffe528020f1c0d1feb338/genshin/models/zzz/character.py#L56)。

「数据」内的代理人、音擎和敌人图鉴共享自适应目录及详情，支持多关键词过滤、重置和窄屏上下布局。图鉴按素材清单加载真实图标和名称，合并同图别名，不显示推算属性或技能。

## 战绩验证与调频异常

- 遇到 `10041`，在「账号管理」选择对应角色，打开「官方战绩验证」。独立隐私窗口可能需要再次登录，可点「站点登录」，再点「打开官方战绩验证」。按官方提示完成后，读取角色并绑定同一角色，回到原页手动刷新。没有验证提示时可参考 [Starward 常见问题](https://starward.scighost.com/zh/docs/faq)，新设备可能需要等待 2～3 天。工具箱不会自动反复请求。
- 调频接口返回 `-1` 时请确认链接时间，重新打开游戏内调频历史后同步。链接时间来自网址中的 timestamp，不能单独证明是否已过期。缓存接口超时或旧链接不可用时，国服可选择对应角色点「同步米游社逐抽」。工具箱不会自动切换账号或数据源。

## 实时便笺

1. 在「账号管理」绑定米游社或 HoYoLAB 角色，再在便笺页的角色下拉框选择。便笺会在打开页面时读取最新绑定和默认角色。
2. 默认活动接口无需填写 Salt 或 Client Type。已有自定义参数可在「高级选项」选中区服，点「恢复自动参数」。App 版本留空时使用 [Starward 参考快照](https://github.com/Scighost/Starward/blob/ae5fcf9759289d86950ec486cf0daeb9a73616cc/src/Starward.Core/GameRecord/GameRecordClientBase.cs#L33) 的国服 2.119.2 或国际服 4.24.0，可自行覆盖。上游可能变更。DS2 对最终查询串计算 `MD5(salt=…&t=…&r=…&b=&q=…)`，界面还支持简单 DS 或按接口需要选择不发送 DS。
3. 点击「刷新便笺」获取电量、刮刮卡、录像店、活跃度和周赏金。原始 `retcode`、`message` 和 HTTP 状态显示在同一页。遇到人机验证时打开「账号管理」中的官方站点，按网页提示完成，再返回手动刷新。
4. 本地计时器每秒根据已读取的便笺推算电量，切换页面后仍会计时。启动工具箱后先刷新，才能收到阈值提醒。游戏内消耗电量后再刷新可校正读数。 [电量恢复规则](https://www.icy-veins.com/zenless-zone-zero/battery-charge)

两区服的活动便笺接口提供了可识别的便笺响应，因此用作默认地址。高级参数也能切换到 App 便笺接口。

| 站点 | 默认活动便笺接口 | 可选 App 便笺接口 |
| --- | --- | --- |
| 米游社 | `https://api-takumi-record.mihoyo.com/event/game_record_zzz/api/zzz/note` | `https://api-takumi.mihoyo.com/game_record/app/zzz/api/note` |
| HoYoLAB | `https://sg-act-public-api.hoyolab.com/event/game_record_zzz/api/zzz/note` | `https://bbs-api-os.hoyolab.com/game_record/app/zzz/api/note` |


## 米游社与 HoYoLAB 账号

1. 在侧栏「账号管理」打开相应站点的官方网页。米游社请点网页右上角头像，在登录窗口选择 App 扫码或手机验证码。短信发送、扫码确认与人机验证由官方页面处理。 [米游社官网](https://www.miyoushe.com/zzz/) · [HoYoLAB 官网](https://www.hoyolab.com/) · [胡桃重制版账号流程](https://snaphutaorp.org/zh/features/mhy-account-switch)
2. 登录后点击「读取已登录角色」，选择《绝区零》角色并确认绑定。新绑定会设为默认角色，已有绑定可通过重新登录更新。HoYoLAB 在「手动绑定 HoYoLAB」里还可通过对应站点的 Cookie、UID 和 Server ID 更新绑定。
3. 服务端要求验证时，可在登录窗口使用「打开官方战绩验证」并按官方页面提示操作。完成人机验证后手动读取角色，或返回便笺、调频页刷新。 [胡桃重制版 1034 说明](https://snaphutaorp.org/zh/advanced/exceptions#状态-1034-验证失败)

登录窗口使用独立的 WebView2 隐私会话。手机号、短信验证码与人工验证输入由站点页面处理。确认绑定时，工具箱仅保存所需站点 Cookie 的 Windows DPAPI `CurrentUser` 加密值，沿用已有角色绑定数据。 [WebView2 隐私会话](https://learn.microsoft.com/dotnet/api/microsoft.web.webview2.core.corewebview2controlleroptions.isinprivatemodeenabled)

## 切换国服与国际服

在「游戏启动 → 客户端管理」选择另一套已安装的官方客户端，关掉游戏，从「切换服务器」下拉框选择目标并点「切换」，也可用「启动游戏」执行切换后启动。工具检查两个目录的配置和待恢复状态，交换并保存路径，恢复纯净启动和当前渠道。切回时选择对应的国服渠道。国际服需在 `config.ini` 的 General 节明确标有 `game_biz=nap_global`。参考 [Starward GameBiz](https://github.com/Scighost/Starward/blob/ae5fcf9759289d86950ec486cf0daeb9a73616cc/src/Starward.Core/GameBiz.cs)。未识别时会阻止切换，请勿手改配置。国际服不参与国服 SDK 切换。此功能不下载客户端，也不转换账号或进度。

## 设置与账号迁移

在设置页使用「导出设置与账号」生成可跨设备导入的 JSON，再用「导入并合并」。迁移主题、模式、分辨率、无边框、电量提醒、本地账号档案与社区角色绑定。同一档案 ID 会更新，其他档案保留。按区服、服务器和 UID 合并绑定，保留目标设备已有登录状态。新角色需在「账号管理」重新登录。文件包含备注和 UID，请私下保存。登录凭证、签名参数、路径、任意启动参数和调频数据均不迁移。调频请使用 UIGF。「导出启动设置」仅供查看本机参数，无法作为迁移包导入。

## 本地账号档案与启动设置

- 「首页 → 本地游戏账号」保存用户填写的备注、区服和可选 UID。选用档案更新本地标记。使用「打开游戏登录入口」启动已配置的游戏，在对应区服的游戏客户端完成登录和切换。检测到游戏已运行时，页面提示在游戏内切换或关闭游戏后重新打开。 [HoYoverse 官方账号说明](https://support.hoyoverse.com/hc/en-us/articles/49686220120217-I-ve-recently-changed-my-device-and-I-ve-lost-my-game-progress-what-should-I-do)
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
| [Microsoft Edge WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4370.26) | [Microsoft 软件许可](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4370.26/License) | 从 NuGet 引用 WPF SDK，在本机 WebView2 运行时显示官方登录与验证页面 |

### 外部工具与实现参考

新版仪表盘与分组导航参考胡桃工具箱重制版的公开文档及 MIT 源码。固定参考版本的许可证见 `LICENSE-SnapHutaoRemastered.txt`。 [胡桃重制版源码](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/tree/4492c1e4ef71a4345fb964d612605af73c1f4c93)

| 仓库 | 许可证 | 实际使用方式 |
| --- | --- | --- |
| [SpectrumQT/XXMI-Launcher](https://github.com/SpectrumQT/XXMI-Launcher) | [GPL-3.0](https://github.com/SpectrumQT/XXMI-Launcher/blob/main/LICENSE) | 第 1 步从独立进程调用用户自行安装的启动器，使用上游公开的 `--nogui --xxmi ZZMI` CLI |
| [leotorrez/ZZMI-Package](https://github.com/leotorrez/ZZMI-Package) | [GPL-3.0](https://github.com/leotorrez/ZZMI-Package/blob/main/LICENSE) | 查阅公开默认配置，确认 Mods 的 `DISABLED` 排除规则及 `F10` 重载键；ZZMI 由 XXMI 管理 |
| [SnapHutaoRemasteringProject/Snap.Hutao.Remastered](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered) | [MIT](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/blob/main/LICENSE) | 参考首页、侧栏、账号登录和人工验证交互、设置卡片、祈愿统计，以及启动前处理渠道配置和 SDK 的流程。 [账号流程](https://snaphutaorp.org/zh/features/mhy-account-switch) · [祈愿记录文档](https://snaphutaorp.org/zh/features/wish-export) · [启动器文档](https://snaphutaorp.org/zh/features/game-launcher.html) |
| [Scighost/Starward](https://github.com/Scighost/Starward) | [MIT](https://github.com/Scighost/Starward/blob/main/LICENSE) | 核对两站点的已绑定游戏角色接口、国服米游社逐抽路由和 `end_id` 分页、六类频段，以及国服和国际服的活动便笺。 [国服实现](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/GameRecord/ZZZ/HyperionZZZClient.cs) · [国际服实现](https://github.com/Scighost/Starward/blob/main/src/Starward.Core/GameRecord/ZZZ/HoyolabZZZClient.cs) |
| [MOPELotus/Lotus-ReFactor](https://github.com/MOPELotus/Lotus-ReFactor) | 代码复用许可待核实 | 核对官方长期调频统计的请求参数和字段，使用独立 C# 实现。 [调频统计参考](https://github.com/MOPELotus/Lotus-ReFactor/blob/main/services/zzzGacha/tuningStats.js) |
| [earthjasonlin/zzz-signal-search-export](https://github.com/earthjasonlin/zzz-signal-search-export) | [MIT](https://github.com/earthjasonlin/zzz-signal-search-export/blob/main/LICENSE) | 核对绝区零 WebView 缓存目录、分页参数及服务器时区 |
| [UIGF-org/UIGF-org.github.io](https://github.com/UIGF-org/UIGF-org.github.io) | [MIT](https://github.com/UIGF-org/UIGF-org.github.io/blob/main/LICENSE) | 依据官方标准及 Schema 定义 `nap` 数据模型、导入校验和导出格式 |
| [UIGF-org/mihoyo-api-sdk](https://github.com/UIGF-org/mihoyo-api-sdk) | [MIT](https://github.com/UIGF-org/mihoyo-api-sdk/blob/main/LICENSE) | 核对 DS2 的签名输入、十进制随机数范围及简单签名的区别 |
| [seriaati/genshin.py](https://github.com/seriaati/genshin.py) | [MIT](https://github.com/seriaati/genshin.py/blob/master/LICENSE) | 交叉核对绝区零便笺的回满秒数、活跃度、周委托与刮刮卡状态 |
| [ajv-validator/ajv-cli](https://github.com/ajv-validator/ajv-cli) | [MIT](https://github.com/ajv-validator/ajv-cli/blob/master/LICENSE) | 开发期间临时使用 5.0.0，以 UIGF 官方 JSON Schema 校验导出样本 |

爱丽丝工具箱的功能代码为独立实现，按本仓库的 [MIT 许可证](LICENSE) 发布。外部工具及参考项目由各自作者维护，仓库通过上述链接标注其用途和许可。

项目独立于游戏官方。开发约束见 [AGENTS.md](AGENTS.md)。

## 成就调研与离线验收

[成就方案调研](ACHIEVEMENTS.md)记录了黎愔成就、扫描器和 Android 离线工具的许可与数据格式。本轮仅调研，未引入上述项目的代码和数据库。

在 Windows 上执行 `dotnet run --project Tests -c Release`。检查程序使用模拟 HTTP 响应、内存配置、测试目录内的假客户端和 WPF 布局，不使用真实账号或启动游戏。
