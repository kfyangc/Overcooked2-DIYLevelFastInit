# 子系统架构与关键不变量

本文档记录 `DIYLevelFastInit` 各核心子系统的设计边界与不可破坏的运行时不变量。修改对应模块前请先核对相关条款。

## 1. 启动初始化、共享依赖包与冲突检测

### 配置读取

插件在 `Awake` 中只绑定 `[Loading]` 下的 [4 个配置项](../README_CN.md#配置说明)。它们共用带有 `Browsable = false` 的 `ConfigurationManagerAttributes`，在 OC2ModSettings 和 BepInEx ConfigurationManager 中均隐藏。英文键名、注释和默认值保持不变，修改文件后重启生效。

### 同步底座与异步后台加载

- Harmony prefix 拦截 `DIYLevelAssetBundleManager.Initialize` 并跳过原版同步全量加载：`RunCheapInit` 同步准备 `common`、静态字段与 DLC 数据，使 `IsInitialized`（`commonBundle != null`）在调用返回前即刻为真，满足原版与下游补丁的同步检查；初始化必须保持幂等。
- `FastInitHost.LoadHeavy` 在后台并行推进两件事：共享依赖包加载/优化（`WLoaderInterop`）与关卡集目录扫描/发布（不互相串行阻塞目录发布）。

### 共享依赖包并行调度与 WLoader 接管（`WLoaderInterop`）

- `WLoaderInterop` 以同等优先级在后台并行加载 DIYLevel `common0*`（不含同步加载的 `common`）和接管的 WLoader `commonW<digits>`，每个包完成后立即单独结算。
- 启用 `Loading.OptimizeSharedCommonBundlesOnStartup`（默认 `true`）时：
  - 已在 `catalog.index` 验证的快速包第 0 帧直接派发 `AssetBundle.LoadFromFileAsync`。
  - 需要转换的 LZMA 共享包（或存在 `.diylevel-fastinit` 工作目录的共享包）按文件体积由小到大进入单个 `InfoBundleOptimizationBatch`，每校验替换完成一个即流式派发异步加载；发生文件替换时失效 `ThumbnailCache`。
  - 共享包转换期间延后 Pass-1 关卡集转换及手动/自动热刷新，确保同一时间只有一个受内存预算约束的转换批次在运行。
  - `FastInitPlugin.OnDestroy` 经 `WLoaderInterop.Shutdown()` 安全取消进行中的转换批次。
- 接管机制：在 `Awake` 安装对 WLoader 私有 `IsBundleLoaded(string)` 的 Harmony prefix（必要时提前 `Assembly.LoadFrom` `Loader.dll`），对 `commonW<digits>` 返回已加载以跳过其串行后台队列。非 Web 关卡也可能引用这些包，因此即使缺少 `requires.txt` 和 `stub_levels.txt`、WLoader 休眠（`_depLoadState == 0`），FastInit 仍调度全部匹配包并保留接管，避免 WLoader 后续激活时重复加载。反射成员契约不匹配时仍退回观察模式。
- 混装与重复检测：`OwnsSharedBundle`（未接管时也从已加载程序集解析 `_loaderDir`）保证将 `Loader.dll` 混装在 `OC2DIYLevel/` 内时不会双加载或触发误报；跨目录真实重复由 `DuplicateCommonDialog` 弹窗告警（优先加载 WLoader 侧），同一磁盘路径不误报。

### 插件冲突防护（`PluginConflictDialog`）

- 检测到旧版 FastInit GUID（`yang.oc2.diylevel.fastinit`）时，本次启动完整停用新版并弹出原生对话框提示旧 DLL 路径。
- 检测到独立版 `ResourceReadFailureBlocker` 时，仅跳过内置 `ResourceFailureBlocker` 初始化并弹窗提示卸载，其余快速载入、转换与联机修复照常工作。绝不静默修改其他插件文件。

---

## 2. 目录索引、启动扫描与热刷新

### 统一目录索引（`CatalogIndexStore`）

- 所有关卡集标量目录（`SetMetadata`、`LevelMetadata`、`PlayerMetadata`，仅含字符串、数值与数组）与已校验的快速包/非包文件指纹（`Name`、`Length`、`Modified`、`Kind`）统一保存于 `BepInEx/cache/DIYLevelFastInit/catalog.index`（magic `0x33434944`、schema 3、32 MiB 上限、拒绝尾随字节、临时文件回读原子替换）。
- 关卡集元数据（magic `0x32434944`、schema 3）同时保存稳定的 `baseUID` 和原始 `uid`。直读和原生提取在创建轻量对象时都恢复这两个字段。旧地图没有 `baseUID` 时保留原来的 `uid`。
- 旧索引中的 schema 2 元数据及历史分散的 `<sha256>.catalog` 缺少 `baseUID`，首次使用时从源文件重读。外层索引仍可复用已校验的文件指纹。读写失败时回退扫描。

### 后台启动扫描与两轮发布（`StartupCatalogScan` / `FastInitPlugin.Discovery`）

- `StartupCatalogScan` 在单个纯托管后台线程加载 `catalog.index`、每目录仅枚举一次顶层文件、对未变更已校验文件跳过 UnityFS 包头探测、划分 Pass-0（无需转换）与 Pass-1（存在 `.diylevel-fastinit` 或 LZMA 包）并预加载 Pass-0 缓存，全程不调用 Unity/BepInEx API。
- **两轮发布与目录序不变量**：
  - Pass-0 跳过 `PrepareSetInfoFiles`，多集缓存未命中时通过 `CatalogMetadataPool`（最多 4 托管线程）并发提取元数据，主线程校验指纹并以约 12 ms 分片批量发布、合并菜单刷新。
  - Pass-1 逐集顺序执行：先跑完该集的转换批次（所有工作线程退出且清理空工作目录），再执行编目并立即发布。`InfoFilesPreparing` 仅在活跃转换批次窗口内为真，按文件粒度阻塞（`InfoFilePreparing` / `PreparingSetDirectory`），允许玩家在后续集合转换期间正常进入已发布集合。
  - 无论哪轮完成，发布时均按原始目录位置插入 `levelSetInfos`，并经 `HealLevelSetButtons` 重建已打开菜单（修复 `DIYLevelEntryUI.AddUI` 仅构建一次按钮的快照守卫）。`levelSetInfos` 最终顺序必须严格等于目录顺序（启动期间始终为目录序子序列），因为街机模组按列表下标映射关卡集。
  - 切图或游玩期间暂停发布；发布前重新校验源文件指纹；启动/热刷新结束时一次性落盘 `catalog.index`。

### 纯托管序列化元数据直读（`SerializedCatalogReader`）

- 缓存未命中时，直接在后台读取带类型树的 little-endian serialized v17、有界独立 LZ4/raw UnityFS 包。
- 仅跟踪本地 set/level/player 与 `MonoScript` 指针，校验实际 `LevelEditorStub` 脚本身份，保持字段与列表顺序，跳过配方、音频与截图引用。
- 内存界限：单解码块上限 8 MiB，使用 `InfoBundleGraph.CatalogSource` 私有解析，绝不调用共享 `Open`/`Required` 缓存，也不触发原生包打开或逐集资源回收。
- 遇到未知布局、缺少类型树、外部标量/脚本指针或未转换的 LZMA 包时，自动回退原版异步原生 `LevelSetInfo` 加载、标量提取、`Unload(false)` 与安全回收等待。

### 自动热刷新（`LevelDirectoryPoller` / `FastInitPlugin.Refresh`）

- 单后台线程每 5 秒轮询关卡根目录及各关卡集顶层文件，仅比对文件名、长度与 UTC 修改时间 ticks（不读文件内容、不递归恢复目录）。无变化时不重置预览、不重建菜单、不触发资源回收。
- 仅当出现新的关卡集或顶层文件增、删、改名时显示右上角刷新进度；内容/时间戳更新或失败重试保持静默（已通知快照与已消费快照分离）。
- DIY 游玩、切图或选档期间延后刷新。执行热同步时置位 `Syncing`（阻止选关与源预览），先排空原生预览及 `DirectCoverReader.ActiveReads == 0`、释放不再需要的 info/CAB 并通过原管理器清扫受影响的 DIY 场景包（不强卸原版依赖与 `common*`），再对新增/变更集合执行转换批次。仅接受成功处理的文件指纹，失败项留待下一轮 5 秒重试。

---

## 3. 原地资源包 LZ4HC 优化与编解码

### 识别、格式与幂等性（`InfoBundleOptimizer` / `UnityFsRepacker` / `Lz4BlockEncoder`）

- 仅读取顶层文件前 8 字节判断 UnityFS 签名，覆盖关卡集顶层 `info*`、`s_*`、`custom_recipes` 等及共享包 `common0*`/`commonW*`；跳过非 UnityFS 与子目录。
- 仅 LZMA 数据触发转换；已是 raw/LZ4/LZ4HC（`FastLayout`）的文件经有界结构检查后跳过且不改写时间戳。
- 流式重打包为 128 KiB 独立输出块，所有输出块（含不可压缩块）统一采用 HC 路径编码（64 KiB 哈希链、最多 256 候选、lazy matching）并标记压缩位 `0x03`，**绝不继承源块的 `Streamed=0x40` 标志**（游戏自带 Unity 2017 的流式 LZ4 回调恒失败）。
- 支持单块 LZMA（保留有界原始字典）与有界 LZ4/raw 输入（单块上限 8 MiB）；多块 LZMA 保留可用原件并记录日志。不将整包解压载荷常驻内存。

### 并发调度、预算与原子替换（`InfoBundleOptimizationBatch`）

- 解压后体积严格大于 128 KiB 的文件分块并行编码，否则内部串行。共享按逻辑核心数建立的 CPU 线程池，单文件待处理块上限为 `2 × 线程数`；等待中的文件线程可协助执行块任务或串行文件，但不可嵌套另一并行文件以防死锁。
- `Loading.ConversionMemoryBudgetMiB`（默认 `800`，范围 `16`–`2048` MiB）用于任务准入预留：按磁盘体积与工作缓冲区估算的较大值预留额度，覆盖排队到校验替换及块排空全过程；单文件大于预算但工作缓冲放得下时独占流式执行，并行放不下则降级串行，连串行都放不下则跳过并记录。
- 原子替换：先通过单遍校验确认源/输出文件哈希、完整解压数据哈希、块边界与 CAB/节点版本一致，再用游戏 Mono 支持的 `File.Replace` 原子替换（不使用截断覆写回退）。提交、回滚与成功原件清理为不可取消临界区；验证通过后删除本次捕获的原件与 `.record`。
- 锁与清理：目录内 `.diylevel-fastinit` 存放跨进程共享目录门与按源文件基名区分的独占替换锁（允许同集不同文件并发，兼容旧版目录独占锁）。非取消批次全部工作线程退出后，若 `.diylevel-fastinit` 仅剩空闲的空锁文件则独占清理并删除该空目录；存在恢复记录、临时文件、未知项或子目录时保留。
- 启动时不再提供历史备份恢复模式。若替换后校验失败，`InfoBundleOptimizer.Commit` 仍用本次替换捕获的原件尝试回滚，并保留故障现场。`BundleFileCache` 仅作历史兼容保留，生产路径不再启用。

---

## 4. 按需加载、跨集依赖与资源生命周期

### 轻量目录与进图共享包门禁

- 公共 `levelSetInfos` 保持轻量 SO 与稳定对象身份；`SceneDirectoryCache` 提供不含重型 `LevelConfig` 的完整目录（位置敏感）。
- 进入关卡（单机/房主异步 `PrepareResources`、客机异步、同步回退 `PrepareLevel`）打开 `info_*` 或加载 `LevelInfoSO` 之前，先经 `WLoaderInterop` 门禁：`AllReady` 为真时零等待放行，否则 `AwaitAllReady` / `EnsureAllReadySync` 将进行中的共享包请求提升至 `priority = 100`，并丢弃在旧 `SettledRevision` 打开的预览缓存 `LoadedSet`。异步等待上限为 `60` 秒（共享包转换期间放宽至 `300` 秒），连续 `20` 秒无进展也会提前结束等待。

### 单关资源定位、跨集依赖与七池适配

- **单关精准加载**：`LevelAssetIndex` 按唯一不区分大小写基名定位选中关卡的 `LevelInfoSO` 并存入 `LoadedLevels`，校验类型、名称与场景一致；缺失、歧义或失败时在原生请求完成后回退至 `LoadedSet.Info`（完整 `LevelSetInfo`）。`PendingLevelInfos` 与 `PendingInfos` 分键管理，同步调用必须汇入进行中请求，绝不并发重复加载。
- **跨集 CAB 依赖（`InfoBundleGraph`）**：解析 UnityFS v6 / serialized v9–21 的外部 CAB 引用，计算选中场景与 info 的完整传递闭包（含环）。仅作依赖打开的 info 包不加载 `LevelSetInfo` 也不构建配置；`SceneDependencies` 按场景独立追踪并在场景离开时单独释放，共享依赖持续保留至最后一个持有者释放。
- **七池适配（`QichiResources`）**：消费 `info_qichi` 前（含冷发现、源预览与双端进图）通过反射调用七池运行库 v10 接口准备 `qichi_assets`，复用或汇入其原生请求并同步其状态字段，避免重复加载。该包所有权归七池运行库，FastInit 绝不卸载；启动前的同步文件读取/解码耗时单独记日志。

### 配置生成、引用兜底与资源回收

- **分帧配置生成**：`PrepareResources` 在单机/房主与客机复用，每帧仅生成 1 套人数配置；`_directoryBuild` 仅包裹单次同步工厂调用，绝不跨越 `yield`。`EnsureResolvedReferences` 在配置生成前校验所有引用数组（0.11.1 独有动态/脚本/持久战成员经反射读取），发现空引用最多卸载并重载 info 两次，仍存在空引用则明确报错指出缺失字段。
- **加载优先级（`BoostEntryPriority`）**：仅对单机/房主进图在排空预览与目录原生请求后临时将 `Application.backgroundLoadingPriority` 提至 `High`，持续至目标或前端 `sceneLoaded`、失败或插件卸载；恢复前检查当前值仍为 `High`，保留其他加载器的修改。
- **双轨所有权与安全释放**：`Levels`（按场景名缓存的可复用目录配置）与 `SceneObjects`（按 `Scene` 结构体跟踪的场景运行期对象）分离管理。场景卸载时销毁 `SceneObjects`（含同关重开）；`isQuit:true` 先清空生成对象与目录引用再放行原版清理。`ReleaseUnused` 仅对未用 info 包解除全量引用并调用 `Unload(false)`（绝不 `Unload(true)` 破坏仍被引用的共享材质），再经 `RequestCleanup` 合并后在前端空闲期（非游玩、非切图、非预览加载、焦点切换 0.5 s 后）调用 `Resources.UnloadUnusedAssets()`。

---

## 5. 联机进图门控、选档保护与洗碗池修复

### 远端客机门控（`ClientLoadGate` / `ClientLoadQueue`）

- 在 `Mailbox.OnMessageReceived` 提前拦截远端可靠 DIY `LevelLoadByName`（早于原回调与 OC2DIYLevel 前缀），完整深拷贝消息 4 字段与发送者/序号/可靠性信封（原版注册表复用可变消息对象）。
- 准备前先发送“开始加载”状态回执，异步准备完毕后在受限重放窗口内只恢复一次同步 `LoadLevelClientPatch`（抑制重复开始回执），绝不提前发送 `LoadedKitchen`。
- 请求严格绑定具体 `mailbox`/`peer`/`connection` 身份；取消立即停止状态过滤，但保留原生请求引脚直至完成排空。房主准备亦持有代次与网络上下文，返回前端、断线或角色变化后绝不以离线身份误续旧关卡。切换至官方 DLC 选档时立即撤销旧 DIY 确认与权限。

### DIY 选档保护（`SaveSelectionState` / `SaveSelectionView`）

- 仅作用于 DIY DLC 15：拦截同帧重入、已打开或切图期间的重复选档与重复 `OnSaveGameReady` 回调，并在抑制时清空残留前端存档载荷防 Update 死循环。
- 确认存档（含“不保存”）后记住本轮结果并停止客机选档倒计时；房主重发请求时复用已选并补发真实就绪回执，进图后不再补发旧选档状态。
- 确认后保留选档框，在原回调隐藏前用自有 Team17 事件系统 suppressor 锁住输入，持续等待 `CanHide()`（不调用 `Hide(false)` 或 `CleanUp`，保持其 Update 运行）；“不保存”仅跳过自身的同步 `ForceClose`，真实断线/邀请关闭仍放行。切图、取消、失败、转选官方关或退出时仅释放自有 suppressor，旧请求收尾绝不解锁新请求。

### 洗碗池脏盘与整摞销毁修复

- `WashingStationCountEvents`：仅替换 `ServerWashingStation.SendAddPlates` 与 `SendCleanedPlate`，房主保持真实脏盘数，发往客机的线上计数封顶 `15`，全部洗完才发 `0`。保持原版序列化器与交互状态消息完全兼容，绝不修改全局序列化器。
- `DirtyPlateStackDestroyFix`：仅将 `ServerMessenger.DestroyEntities` 中的脏盘摞根节点改走原版单实体 `DestroyEntity`，由客户端连同子盘子一起销毁，避开递归销毁消息 16 元素定长数组限制；不拆离子盘子，也不影响其他物体销毁流程。

---

## 6. 封面直读与内置资源读取失败拦截

### 封面直读与内存缓存（`DirectCoverReader` / `ThumbnailCache` / `OnDemandResources.Preview`）

- `PreviewPrefix` 必须同步调用 `ThumbnailCache.Hide`，绝不同步套用图片或同步触发加载：下游如 `DIYLevelSorting` 会在前缀返回后重置 `Image.sprite` 并激活容器，若同步写入会被覆盖或误判为空图。
- 内存缓存未命中时，`PreviewPrefix` 立即在线程池发起纯托管 `DirectCoverReader`（与 `PreviewRoutine` 的首帧 `yield return null` 重叠）。`DirectCoverReader` 解析独立 LZ4/raw `info*` 包的块表（轻量按集缓存），沿 `LevelInfoSO.screenshot -> Sprite -> Texture2D` 读取 `.resS` 或内联 mip 0：未压缩 `RGB24`/`RGBA32`/`ARGB32`/`BGRA32` 在后台线程缩放到不超过 `640 × 360`，`DXT1`/`DXT5` 在主线程经 `Texture2D.LoadRawTextureData` + `Apply(false, true)` 上载，完全绕过原生 `AssetBundle` 加载、`ReadPixels`、`EncodeToPNG` 与 `Resources.UnloadUnusedAssets()`。
- 不支持的场景（LZMA 包、跨包外链纹理/精灵、旋转打包精灵、不支持的纹理格式）无缝回退原生异步 `LoadPreview`。
- `ThumbnailCache` 为纯内存字节预算 LRU（上限 `24 MiB` / `64` 张，按关卡集 `(InfoLength, InfoMtimeUtc.Ticks)` 独立校验，进图与退出时清空）；缓存副本严格私有，绝不写入公共目录 SO。启动磁盘预热（`QueueThumbnailWarmup`）保持空操作。

### 内置资源读取失败拦截（`ResourceFailures/`）

- `ResourceFailureBlocker` 拥有独立 Harmony 实例，不另起插件或 tick 宿主；在 FastInit 核心补丁之后创建，在 `Update` 的优化提前返回之前驱动，退出时释放监听、程序集事件与补丁；保留原 `MetaGameProgress.ByteLoad` 延迟安装窗口，并校验游戏 `Assembly-CSharp` MVID。
- 为规避游戏 Mono 共享引用类型泛型补丁导致的原生崩溃，`ResourceAssetObserver` 在非泛型 DIY 方法调用点将 `PseudoPrefabManager.LoadAsset<T>` 改写为未打补丁的普通泛型转发方法，原样保留实际类型参数与异常。
- 按 `PseudoPrefabSO` 参数区分 `RecipeHelper` 重载（兼容 `0.11` 新增 `GameObject` 重载）。仅必需资源失败并逃逸 `SetupConfig` 或资源准备时激活阻断与错误弹窗；场景运行期辅助函数异常与容忍的可选空值仅保留诊断日志，不独立阻断关卡。
- 通知按单次加载尝试去重（允许重选同一关卡再次提示），待显示队列上限 `5` 条，无整局总数上限；详细会话日志位于 `BepInEx/logs/oc2.diylevel.fastinit.resource-failures/`，最多保留 `20` 份。

---

### 玩家提示与求助信息

- `PlayerHelp` 将准备失败、选档读取失败和旧式异常消息归类成玩家可执行的操作。关卡直接引用的文件与其他失败或等待中的文件分别记录。检查未完成时不能由默认计数推断缺件。具体技术原因仍保留在日志。
- `HelpDialog` 在主线程查找关卡名称及版本。原生弹窗实际可见时写入一次系统剪贴板并核对结果，排队、更新布局、等待提示不触发复制。求助文本不使用异常原文、绝对安装路径、玩家姓名或房间标识。不会自动发送。打开目录只接受插件目录内存在的本地文件夹。
- 额外操作使用原生确认按钮，将游戏默认聚焦的第二个按钮设为确定。两种按钮及取消均通过相同的关闭回调。选档失败仍等原生窗口关闭后才解除拦截，绝不自动重放进关。
- `BackgroundHelp` 在菜单空闲时合并地图列表问题，自动刷新不重报同一批文件。回滚无法验证时优先保留恢复文件，本次进程内停止自动再次优化该文件。断线提示仅关联游戏实际发出的连接丢失事件。

## 7. 统一 12 语种国际化（`Infrastructure/I18n.cs`）

- 全部玩家可见文本（`T17DialogBox` 弹窗、前端 `T17Text` 菜单与 DLC 描述、右上角 IMGUI 进度条）统一收敛在单一文件 `Infrastructure/I18n.cs`（带 UTF-8 BOM）内，以强类型枚举 `TextKey` 搭配 `I18n.Get` / `I18n.Format` 获取；配置注释与 BepInEx 诊断日志保持英文不变。
- 12 种 `SupportedLanguages`（`en`、`zh-CN`、`zh-TW`、`ja`、`ko`、`fr`、`it`、`de`、`es`、`ru`、`pl`、`pt-BR`）各自维护独立词条数组（`Chinese` 简体与 `ChineseTraditional` 繁体独立翻译），并将分隔符、括号与计数后缀纳入 `TextKey`，业务代码不保留语种条件分支；缺失或格式化异常自动回退 `English`。
- 语言解析动态查询 `Localization.GetLanguage()`（离线测试可通过 `I18n.LanguageOverride` 覆盖），异常或词条缺失回退 `English`。
- 右上角 IMGUI 进度条（`FastInitPlugin.Progress.cs`）优先复用场景中已加载的 `T17Text` 字体；首帧未就绪时按当前语种经 `Font.CreateDynamicFontFromOSFont` 创建系统动态字体兜底。`OnDestroy` 经 `DisposeProgressFont()` 仅销毁自建的 OS 动态字体，绝不销毁借用的游戏字体。

