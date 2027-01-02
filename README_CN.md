# DIYLevelFastInit

[English README](README.md) · [开发指南](docs/development.md) · [历史发布说明](docs/releases/)

FastInit 1.11.3 需要《Overcooked! 2》、BepInEx 5 和 [OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) **0.12.0 或更高版本**。当前以 0.12.0 的接口为准。旧版 DIYLevel 请使用对应的历史发行包。

## 启动与选关

- 只需安装 `DIYLevelFastInit.dll`。默认在独立的 64 位进程中转换。Windows 使用系统的 .NET Framework，原生 Linux 和 macOS 通过内嵌的 x86_64 启动器复用游戏的 Mono。Mac 启动器已交叉编译并检查，尚未在 macOS 实测。Apple 芯片需要 Rosetta 才能运行这个启动器。
- 转换器启动失败或未返回全部结果就退出时，游戏内后台线程会接手尚未收到结果的文件，调度预算最高 800 MiB。已启动的转换器必须确认退出后才能重试。主动取消不会触发重试。
- 允许游戏在准备自制关卡期间继续加载玩家档案。右上角显示进度。共享包与关卡集检查结束后，FastInit 调用 DIYLevel 原生目录扫描、元数据生成和联机检查。
- 并行加载额外的共享包，可接管 WLoader 的 `commonW*`。检测重复的共享包并提示。
- 启动时将符合条件的 LZMA 资源包原地转换为独立块 LZ4HC。转换前建议自行备份。校验通过后替换文件并清理原件，卸载插件不会恢复压缩格式。已有 raw、LZ4、LZ4HC 包保持原样。
- 转换失败的关卡集和能识别出的依赖集不进入本次目录。其他关卡集仍可使用。共享包转换失败时尝试加载原文件。必需的基础包 `common` 缺失或损坏会使整个 DIY 功能不可用。
- 每五秒检测一次关卡目录变化，在前端空闲时重新准备目录。游玩、选档和联机检查期间暂缓刷新。原生目录处理期间 DIY 入口暂不可用。
- 可选的 LevelBrowser 直达入口只为目标厨房生成配置。原生世界地图保留整集配置。封面和选档由相应入口负责。
- 保留跨集 CAB 依赖加载、超过 15 个脏盘的联机计数修复和整摞脏盘销毁修复。各地图运行库自行负责专用资源的加载。

## 安装与回退

关闭游戏，将旧 DLL 备份到 `BepInEx/plugins/` 之外。把新文件放到 `BepInEx/plugins/DIYLevelFastInit.dll`，避免重复安装。回退时关闭游戏，移出新 DLL 并恢复与 DIYLevel 匹配的旧版。

若有地图缺失，点击 FastInit 警告框中的“打开日志目录”，在 `BepInEx/LogOutput.log` 中搜索 `Excluded`，确认对应的关卡集与资源包。修复文件后等待刷新或重启游戏。详见[故障排查](docs/diagnostics.md)。

## 配置

配置文件为 `BepInEx/config/oc2.diylevel.fastinit.cfg`，以下选项位于 `Loading`。

| 选项 | 默认值 | 用途 |
| --- | --- | --- |
| `AutoConversionMemoryBudget` | true | 独立进程按当前可用内存的 90% 动态调度。首次升级时，已有非默认预算的用户继续使用固定模式 |
| `ConversionMemoryBudgetMiB` | 800 | 关闭自动模式后生效，固定预算范围 16–16384 MiB |
| `OptimizeSharedCommonBundlesOnStartup` | true | 转换额外的共享包，基础包 `common` 除外 |
| `TakeOverWLoaderSharedBundles` | true | 统一调度兼容的 WLoader 共享包 |
