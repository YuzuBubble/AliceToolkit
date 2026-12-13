# 绝区零本地素材包

- 国服游戏公告及封面为 2026-12-13 的官方公告快照，卡片分类取自 `tag_label`。封面来自接口返回的 `banner` 地址。 [官方公告](https://sdk.mihoyo.com/nap/announcement/index.html?bundle_id=nap_cn&game=nap&game_biz=nap_cn&lang=zh-cn&level=60&platform=pc&region=prod_gf_cn&uid=1#/)
- 代理人和音擎依据 Enka Network 的角色和音擎 ID、简中名字和图标路径对应。 [Enka Network 文档](https://github.com/EnkaNetwork/API-docs/blob/9d65ef057a72afdc2f66f93fc793af5faf21e23f/docs/zzz/api.md)
- 邦布、驱动盘和材料使用绝区零 BWIKI 已公开的图标和立绘。 [邦布图鉴](https://wiki.biligame.com/zzz/邦布图鉴) · [驱动盘示例](https://wiki.biligame.com/zzz/激素朋克) · [材料筛选](https://wiki.biligame.com/zzz/材料筛选)
- 敌人图标取自 Gachabase 的 Release 图鉴。 [敌人图鉴](https://zzz.gachabase.net/enemies/all/release/3.0.0/16751941?lang=chs)
- 侧栏沿用同一套本地图标，包含母带、以太电池和绳网信用等道具图。 [材料筛选](https://wiki.biligame.com/zzz/材料筛选)

`GameMedia.json` 逐项列出原图来源、本地路径和 SHA-256，常用别名共用同一张图。游戏素材 © miHoYo，原始素材权益归各权利方所有。项目代码的 MIT 许可独立于游戏素材。 [绝区零官方素材指引](https://www.hoyolab.com/article/30075725?lang=en-us)

游戏原图保存在本机的 `announcements/` 和 `icons/` 目录。使用 PowerShell 7 从仓库根目录执行以下命令，验证缓存并从原图源补齐缺失的文件。

```powershell
pwsh -File .\Assets\GameMedia\Restore-GameMedia.ps1
dotnet build
```

未还原素材时项目也可以编译，界面会显示文字或通用图标。还原后构建会把图像嵌入程序集，以便离线使用。
