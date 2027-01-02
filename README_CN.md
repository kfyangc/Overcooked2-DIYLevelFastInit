# DIYLevelFastInit

[English README](README.md) · [开发指南](docs/development.md) · [历史发布说明](docs/releases/)

此开发分支需要《Overcooked! 2》、BepInEx 5 和 [OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) **0.12.0 或更高版本**。当前以 0.12.0 的接口为准。旧版 DIYLevel 请使用对应的历史发行包。

## 启动与选关

- 只需安装 `DIYLevelFastInit.dll`。转换需要 64 位 Windows 和 .NET Framework 4.7.2 或更高版本。插件按需将内嵌的 x64 转换程序写入 BepInEx 缓存目录，后台运行并在正常退出后删除。全是可直接使用的包且无恢复任务时跳过此步骤。
- 转换的内存分配在独立进程中，游戏内的 Unity 资源仍受 32 位地址空间限制。两个进程共用系统内存、CPU 和磁盘。转换器无法启动时，等待转换的关卡集本轮不可用，已通过检查的关卡集仍可使用。
- 允许游戏在准备自制关卡期间继续加载玩家档案。右上角显示进度。共享包与关卡集检查结束后，FastInit 调用 DIYLevel 原生目录扫描、元数据生成和联机检查。
- 并行加载额外的共享包，可接管 WLoader 的 `commonW*`。检测重复的共享包并提示。
- 启动时将符合条件的 LZMA 资源包原地转换为独立块 LZ4HC。转换前建议自行备份。校验通过后替换文件并清理原件，卸载插件不会恢复压缩格式。已有 raw、LZ4、LZ4HC 包保持原样。
- 转换失败的关卡集和能识别出的依赖集不进入本次目录。其他关卡集仍可使用。共享包转换失败时尝试加载原文件。必需的基础包 `common` 缺失或损坏会使整个 DIY 功能不可用。
- 每五秒检测一次关卡目录变化，在前端空闲时重新准备目录。游玩、选档和联机检查期间暂缓刷新。原生目录处理期间 DIY 入口暂不可用。
- 可选的 LevelBrowser 直达入口只为目标厨房生成配置。原生世界地图保留整集配置。封面和选档由相应入口负责。
- 保留跨集 CAB 依赖加载、超过 15 个脏盘的联机计数修复和整摞脏盘销毁修复。各地图运行库自行负责专用资源的加载。

## 安装与回退

关闭游戏，将旧 DLL 备份到 `BepInEx/plugins/` 之外。把新文件放到 `BepInEx/plugins/DIYLevelFastInit.dll`，避免重复安装。回退时关闭游戏，移出新 DLL 并恢复与 DIYLevel 匹配的旧版。

若有地图缺失，请在 `BepInEx/LogOutput.log` 搜索 `Excluded`，确认对应的关卡集与资源包。修复文件后等待刷新或重启游戏。详见[故障排查](docs/diagnostics.md)。

## 配置

配置文件为 `BepInEx/config/oc2.diylevel.fastinit.cfg`，以下选项位于 `Loading`。

| 选项 | 默认值 | 用途 |
| --- | --- | --- |
| `AutoConversionMemoryBudget` | true | x64 转换器按当前可用物理内存调整并发。首次升级时，原先设置了非 800 MiB 预算的用户默认继续使用固定值 |
| `ConversionMemoryBudgetMiB` | 800 | 关闭自动模式后生效，固定预算范围 16–16384 MiB |
| `OptimizeSharedCommonBundlesOnStartup` | true | 转换额外的共享包，基础包 `common` 除外 |
| `TakeOverWLoaderSharedBundles` | true | 统一调度兼容的 WLoader 共享包 |

自动模式通常使用可用物理内存的一半，低于 4 GiB 时尽量给系统和游戏留出 2 GiB，预算范围为 128 MiB 至 16 GiB。例如，可用 8 GiB 时预算为 4 GiB。调度器在补充任务时重新采样，不中断已启动的转换。预算按任务估算，实际进程内存可能更高。读取系统内存失败时回退到 800 MiB。
