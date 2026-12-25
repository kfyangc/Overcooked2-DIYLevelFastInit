# DIYLevelFastInit

《Overcooked! 2》[OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) 的启动、内存与稳定性优化补丁。

[English README](README.md) · [发布说明](docs/releases/) · [开发文档](docs/development.md)

## 前置要求

- 《Overcooked! 2》与 **BepInEx 5**
- **OC2DIYLevel** `0.10.0`、`0.11.0` 或 `0.11.1`（单个 DLL 同时支持三个版本）
- 以下可选模组安装后自动适配：`OC2DIYLevelRuntimeWLoader`（Web 导出关卡）、`OC2StageThumbnailPreview`（封面预览）、七池运行库（`info_qichi` / `qichi_assets`）、`DIYLevelSorting`（排序插件）

## 核心功能

- **快速启动与单文件目录索引**：保留完整轻量关卡目录并统一缓存至 `BepInEx/cache/DIYLevelFastInit/catalog.index`。新增关卡集在后台扫描编目，就绪后按目录顺序即时出现在“更多关卡”中，不再冻结主菜单。
- **资源包原地 LZ4HC 优化**：启动时自动识别关卡集目录内的 LZMA 压缩 UnityFS 资源包（`info*`、`s_*`、`custom_recipes` 等）以及共享依赖包（DIYLevel `common0*` 与接管的 WLoader `commonW*`，不含同步加载的 `common`），校验内容完全一致后原地替换为 128 KiB 独立块 LZ4HC 包。已是 raw/LZ4/LZ4HC 的包直接跳过并将已校验指纹记入 `catalog.index`。
- **按需加载与内存回收**：单机、房主与远端客机均仅在进图时按需加载所选关卡的 info 资源包、跨关卡集传递依赖与四人配置；离开关卡后释放不再使用的 info 包与场景运行期对象，降低 32 位进程内存压力。
- **封面图按需直读**：直接从独立块 LZ4/raw 格式的 `info*` 包后台按需解析封面图，使用 24 MiB / 64 张纯内存 LRU 缓存（不支持格式自动回退原生异步预览），无需写入磁盘 `.thumb` 缓存，也不再在启动时后台预热。
- **自动热刷新**：后台每 5 秒检测关卡目录变更，在前端安全应用新增、删除或更新的关卡集；游玩、切图或选档期间自动延后刷新。
- **联机、选档与玩法修复**：加固 DIY 选档交互与房主/客机进图握手；修复洗碗池超过 15 个脏盘时客户端提前停止洗碗的问题（仅需房主安装），并避免整摞大量脏盘销毁时触发递归销毁数量上限。
- **内置资源读取失败拦截与冲突检测**：融合 Github@CH3NGY2 提供的 `ResourceReadFailureBlocker`，在必需模板/配方资源缺失时优雅中止进图并弹出多语言原生错误框，避免卡在选档空白界面；启动时自动检测旧版冲突 DLL、独立版失败拦截 DLL 与重复的 `common*` 资源包。
- **全量 12 语种界面本地化**：全部原生弹窗、前端菜单文案与右上角进度提示跟随游戏当前语言，支持游戏原生全部 12 种语言（`en`、`zh-CN`、`zh-TW`、`ja`、`ko`、`fr`、`it`、`de`、`es`、`ru`、`pl`、`pt-BR`）。

## 安装、升级与回退

### 安装或升级

1. 关闭游戏。
2. 将现有的 `BepInEx/plugins/DIYLevelFastInit.dll` 备份到 `BepInEx/plugins/` **目录之外**。
3. 将新的 `DIYLevelFastInit.dll` 放入 `BepInEx/plugins/`，重新启动游戏即可。

### 进不了关卡时怎么办

先看弹窗里的地图名称和下一步操作。出现「打开文件夹」时，可以直接查看相关文件。「刷新列表」只重新检查地图，不会自动进关。等候提示消失后再选一次即可。选档时出错请保留存档。

**弹出错误或安装冲突提示时会自动覆盖剪贴板。** 看到「求助信息已复制」后，可直接粘贴给地图作者或插件维护者。内容可能包含地图名称和版本、游玩人数、联机身份、相关插件及文件相对位置。建议先粘贴到记事本确认再分享。插件不会自动发送消息。复制失败时请截图求助。普通加载进度和等待提示不会复制。

如果提示无法确认地图文件已经恢复，请保留地图和备份，暂时换其他地图。先向维护者求助，再决定是否覆盖文件。

### 清理冲突插件

- **旧版 FastInit（`yang.oc2.diylevel.fastinit`）**：不可与 1.3 时代旧版共存。若启动时检测到旧版，新版会主动停用并弹出原生提示框指出旧插件的位置。请退出游戏，只把标出的旧版移到桌面备份后重启。
- **独立版 `ResourceReadFailureBlocker`**：该功能已内置。请从 `BepInEx/plugins/` 移出独立版 DLL（如 `OC2DIYLevel-ResourceReadFailureBlocker-选档空白修复.dll`）。若仍保留，本次启动将停用内置失败拦截并弹窗提示卸载，其余功能照常运行。
- **重复 `common*` 资源包**：跨目录存在重复的 `common*` / `commonW*` 包时，请先核对是否重复安装。文件加载顺序无法说明哪个版本较新，不确定时把清单发给整合包提供者，不要自行删除素材。

### 回退

关闭游戏并恢复此前备份的 DLL（或直接删除 `DIYLevelFastInit.dll`）。已原地转换为 LZ4HC 的资源包仍可直接被原版 OC2DIYLevel 读取。关闭游戏后删除 `BepInEx/cache/DIYLevelFastInit/` 即可在下次启动时重建目录缓存。

## 配置说明

下列 4 项仅通过 `BepInEx/config/oc2.diylevel.fastinit.cfg` 的 `[Loading]` 节设置，修改后重启游戏生效。OC2ModSettings 和 BepInEx ConfigurationManager（F1）均隐藏这 4 项。旧版配置文件中可能保留其他键，插件会忽略它们。

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `OptimizeInfoBundlesOnStartup` | `true` | 启动时将关卡集目录内 LZMA 压缩的 UnityFS 包（`info*`、`s_*`、`custom_recipes` 等）原地转为 128 KiB LZ4HC。校验通过后不保留原件备份。 |
| `OptimizeSharedCommonBundlesOnStartup` | `true` | 启动时将共享依赖包（`common0*` 与接管的 `commonW*`，不含 `common`）中的 LZMA 包原地转为 128 KiB LZ4HC，大幅降低加载耗时与常驻内存。校验通过后不保留原件备份。 |
| `ConversionMemoryBudgetMiB` | `800` | 并发转换任务的估算调度预算（`16`–`2048` MiB），仅用于控制任务准入，不是进程总内存硬上限。 |
| `TakeOverWLoaderSharedBundles` | `true` | 由 FastInit 与 `common0*` 一并并行调度 WLoader 的 `commonW*` 共享包，并在进图前等待就绪。设为 `false` 可恢复 WLoader 原生调度。 |

插件优先直读目录元数据、单独加载所选关卡，失败时自动回退到原生加载。进图时最多等待共享包 60 秒，转换期间放宽至 300 秒，连续 20 秒无进展也会结束等待。启动时不再恢复历史备份，原地替换校验失败时仍会自动尝试回滚。

## 已知边界与排障

- **首次转换耗时**：首次遇到 LZMA 压缩的关卡集或共享依赖包时，启动会出现一次性转换等待（右上角显示地图准备进度），后续启动直接跳过已校验文件。校验替换完成后不再保留原 LZMA 备份。
- **加载与内存边界**：进图仍需打开目标包容器及其跨集传递依赖；`common*` 与其他模组持有的常驻资源不在本补丁回收范围内；单个复杂配置生成或 Unity 场景激活仍可能出现短暂卡顿。联机或使用完整关卡列表前，请等待初始目录加载完成。
- 如果维护者需要进一步排查，按[日志与排查](docs/diagnostics.md)查找对应记录。分享前请检查是否含有个人信息。

## 相关文档与声明

- [发布说明](docs/releases/) — 各版本 12 语种发布说明
- [第三方声明](THIRD_PARTY_NOTICES.md) — 内置 `ResourceReadFailureBlocker` 与 LZMA SDK 解码器署名
- 开发者文档：[开发与构建](docs/development.md) · [子系统架构](docs/architecture.md) · [日志与排查](docs/diagnostics.md)

社区第三方补丁，与 Team17、gua248 无关。基于对 OC2DIYLevel 的互操作分析开发，不含其原始代码。
