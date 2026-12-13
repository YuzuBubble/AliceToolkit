# 绝区零成就管理调研

本轮只研究可复用方案。现有成就页面仍是样例，不能代表用户的实际解锁情况。

## 查到的项目

| 项目 | 可借鉴的做法 | 本项目的处理 |
| --- | --- | --- |
| [Ticca-Liyin/zzz.liyin.space](https://github.com/Ticca-Liyin/zzz.liyin.space) | 用成就 ID 关联条目与玩家进度 | 仓库声明 GPL-3.0。本轮未复制其代码、图片和条目库 |
| [idk500/zzzod-plugin-achievement-scan](https://github.com/idk500/zzzod-plugin-achievement-scan) | OCR 扫描并导出黎愔可读的完成列表，同时输出报告供复核 | GPL-3.0。只核对[导出函数](https://github.com/idk500/zzzod-plugin-achievement-scan/blob/c70de02f350e70d269f25388ea40963963ac507e/achievement_scan/achievement_db.py)，不引入插件或自动操作游戏 |
| [Aitidi/zzz-achievement-tracker-android](https://github.com/Aitidi/zzz-achievement-tracker-android) | 离线维护状态、版本化数据与本地 JSON 导入导出 | 未确认可复用许可，只参考流程 |
| [genshin.py 的绝区零战绩模型](https://github.com/seriaati/genshin.py/blob/e5b25630a75e0125413ffe528020f1c0d1feb338/genshin/models/zzz/chronicle/stats.py) | 可读 achievement_count | MIT。该字段提供总数，无法从总数还原具体完成项 |

## 建议的首版

1. 以「区服、UID、成就 ID」保存用户状态。将目录版本、来源与完成记录分开保存，更新目录时保留未知 ID。正式发布前单独核实目录及素材的使用许可。
2. 先兼容上述扫描器的 JSON。根对象包含 info 与 list。info.export_app 为 liyin，info.export_timestamp 是毫秒时间戳。list 按 ID 索引，子对象含 id 和 status。该扫描器只输出 status 为 3 的完成项。此格式是项目约定，不能当作 UIGF 标准。
3. 导入前让用户明确目标 UID，因为上述文件没有账号信息。校验键与 id 一致，预览新增、重复、未知和异常项，确认后原子保存。只合并完成项，缺席条目不撤销。导出时间不能用作解锁时间。
4. 保留手动勾选、撤销、备份和恢复。可用战绩总数辅助复核。若要支持 OCR，优先在用户选取的截图上离线识别，并让用户确认低置信度结果。无需额外服务器。
