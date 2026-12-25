# 日志、性能测量与验证指南

本文档用于开发调试、性能分析和实机回归验证。

## 日志文件位置

| 日志 | 路径 | 用途 |
| --- | --- | --- |
| BepInEx 主日志 | `<GameDir>/BepInEx/LogOutput.log` | FastInit 启动、目录、转换、进图、预览、联机与材质审计日志（检索 `DIYLevel FastInit`） |
| 资源读取失败会话日志 | `<GameDir>/BepInEx/logs/oc2.diylevel.fastinit.resource-failures/` | 每次触发资源失败观测时的详细诊断，最多保留 20 份 |
| OC2DIYLevel 调试日志 | `<GameDir>/BepInEx/plugins/OC2DIYLevel/logs/logs_info_*/BepInExDebugLog.log` | 原插件侧加载细节 |
| Unity 原生输出日志 | `%USERPROFILE%/AppData/LocalLow/Team17/Overcooked2/output_log.txt` | 原生引擎错误、Shader/AssetBundle 底层报错与崩溃栈（部分原生日志仅出现在此处） |

## 关键日志关键字

排查“启动慢”问题时，保留从 `LoadHeavy started` 到 `startup timing:` 的完整日志段即可定位瓶颈所在阶段。

### 启动、共享依赖包与冲突检测

- `startup synchronous common setup: ... ms`：同步 `common` 初始化耗时。
- `web loader shared bundle takeover armed: ...` / `web loader not found; shared bundle takeover off` / `web loader shared bundle takeover released: ...`：WLoader 接管状态。
- `shared dependency bundles: ...` / `shared bundle settled [...]` / `shared dependency bundle LZ4HC optimization ...`：共享依赖包（`common0*` / `commonW*`）并行加载与原地转换进度。
- `duplicate common bundle detected [...]` / `common bundle already loaded from same path [...]`：跨目录真实重复与同路径去重记录。

### 目录扫描、统一索引与热刷新

- `LoadHeavy started` → `startup catalog scan: ... sets, ...` → `FastInit complete: ... level sets available`：后台扫描与整体完成。
- `catalog cache hit: ...` / `catalog cache miss [...]: ...` / `catalog index saved: ... entries`：`catalog.index` 命中、未命中原因与落盘数量。
- `catalog metadata prefetch pool started: ...` / `catalog metadata read [...]: ...` / `catalog metadata fallback [...]: ...`：纯托管直读元数据成功或回退原生扫描的原因。
- `level set [...] ready (... metadata only)` / `level set menu rebuilt: ... entries` / `lightweight scene directory: ... levels, no recipe configs`：按集发布、菜单重建与轻量场景目录构建。
- `startup timing: complete=..., totalMs=...`：启动各阶段耗时总览。**注意**：字段均为挂钟耗时且存在嵌套包含关系（如 `infoPreparationMs` 为逐集转换耗时之和，属于 `catalogMs` 的子集），切勿把总计与子项重复相加。

### 原地资源包 LZ4HC 转换

- `startup level bundle optimization started [...]` / `startup level bundle preparation complete [...]`：单关卡集转换起止统计。
- `level bundle optimized in place; original discarded` / `level bundle optimization complete`：单包原地替换成功与批次汇总。

### 进图准备、跨集依赖与七池资源

- `async level preparation started: ...` / `async client level preparation started: ...`：单机/房主与远端客机异步进图开始。
- `waiting for shared dependency bundles before entry: ...` / `shared dependency bundles ready after ... ms` / `shared dependency wait timed out ...`：进图前共享包等待与超时记录。
- `level bundle ready: ...` / `level info asset ready: ...` / `async ... level resources ready: ...` / `on-demand config ready: ...`：分阶段进图耗时（单套配置耗时 ≥ 50 ms 时额外以 Info 级别记录）。
- `level references unresolved: ...` / `reloading level info to resolve references: ...`：进图引用兜底校验与重载重试。
- `level loading priority: ... -> High [...]` / `level loading priority released: ...`：房主/单机进图临时高优先级范围及交给原生切图后的耗时。
- `info bundle source: ... (source file)` / `on-demand info released: ...` / `info dependency released: ...` / `on-demand config released: ...` / `scene runtime objects released: ...`：资源包读取来源与生命周期释放记录（注意：已解除引用的资产需等待前端 `Resources.UnloadUnusedAssets()` 后才真正回收）。
- `Qichi runtime request startup: ... ms before async wait` / `Qichi dependency loading: ...` / `Qichi dependency ready: ...`：七池独立背景包同步启动耗时与就绪时机；新进程中应早于 `info_qichi` 加载且不出现重复 `Memory` 包警告。

### 封面预览、联机选档与材质审计

- `thumbnail cache hit: ... (memory, 0 ms)` / `thumbnail ready: ...` / `thumbnail direct fallback [...]: ...`：封面内存 LRU 命中、直读/异步完成与回退原生原因。
- `DIY client level message deferred: ...` / `DIY client loading acknowledged before resources: ...` / `DIY client level message resumed: ...` / `DIY client level preparation cancelled: ...`：远端客机消息延后、提前确认开始加载、单次重放与取消记录。
- `DIY client state sent: ...` / `stale/duplicate DIY client state ignored: ...` / `DIY client disconnect path: ...`：进图后两分钟内的客机状态与断线调用链诊断（只记录不改变行为）。
- `DIY save dialog opened/closed` / `DIY save choice confirmed` / `DIY server save acknowledgement received` / `DIY ... save UI retained with input locked during resource preparation` / `duplicate DIY ... ignored`：选档保护与去重记录。
- `scene material audit [...]: ...` / `scene material missing [...]` / `scene material invalid [...]`：进入 DIY 场景两帧后的只读材质 Shader 检查（不自动替换材质；粒子渲染器的空材质槽可能为刻意配置，不应误判为地板材质缺失）。

## 32 位进程内存测量方法

*Overcooked! 2* 为 32 位进程，虚拟地址空间枯竭比物理内存更早引发崩溃。测量与对比内存优化时必须同时记录：

1. **Private Bytes（专用字节）**
2. **Virtual Size / Virtual Address Space（虚拟地址空间）**
3. **Working Set（工作集）**
4. **采集时的精确游戏状态**（主菜单冷启完成、浏览 N 张封面后、关卡内、跨集切换后、返回前端并空闲数秒待 `UnloadUnusedAssets` 完成后）

注意：仅工作集偏小不能证明 32 位地址空间占用低；磁盘缓存文件体积不等于运行时内存占用；场景切换期间允许存在短暂峰值，不能仅凭单次瞬时读数判定泄漏。

## 实机回归验证清单

离线测试（`./tests/run-tests.ps1`）与 Harmony 签名检查仅覆盖托管逻辑，**不能替代实机验证**。涉及加载、界面、编解码或联机改动时，应按受影响范围核对以下实机项，并在报告中明确区分“已实测项”与“未实测项”：

- [ ] **冷启动与热启动**：清空 `catalog.index` 冷启 + 二次热启，确认 `catalog.index` 复用、无主菜单冻结、目录顺序与文件夹一致
- [ ] **原地 LZ4HC 转换**：含 LZMA 包的关卡集与 `common0*`/`commonW*` 首次转换完成且二次启动跳过不改时间戳
- [ ] **浏览、排序与封面预览**：快速切换关卡、`DIYLevelSorting` 排序、直读封面显示正常且无空图闪烁
- [ ] **选档交互**：新建/读取存档、“不保存”、快速连点防重入、确认后选档框保留锁输入至切图、取消或改选官方 DLC 正常解锁
- [ ] **进图、重开与跨集切图**：单人/房主进图、连续重开同一关、跨关卡集切图、返回主菜单后内存回落
- [ ] **跨集依赖专项**：已安装 `young_v0.3/s_zhuzi_2`（场景材质依赖 `test_level/info_test_level` 的 CAB）地板材质渲染正常
- [ ] **七池冷启动专项**：全新进程首次进入 `s_qichi_1_5`，核对背景网格与材质正常且无重复 `Memory` 包
- [ ] **热刷新**：前端新增/删除/更新关卡集后 5 秒内自动生效；游玩/选档期间不触发刷新
- [ ] **双人 Steam 联机**：房主与远端客机进图、切图、中途取消、断线重连、从 DIY 切回官方关卡
- [ ] **洗碗池专项**：洗碗池放入 > 15 个脏盘（如 20 个）时原版客机可全部洗完；整摞脏盘销毁正常无异常复制
- [ ] **异常与冲突弹窗**：缺失必需资源触发原生错误框且确认后可重新选关；旧版 FastInit / 独立失败拦截 / 重复 `common*` 弹窗正确提示

### 玩家提示与剪贴板实机回归

- [ ] 用测试地图验证缺少地图文件、列表未更新、同名文件、七池插件未加载和普通选档异常。先选「确定」再单独检查「打开文件夹」「安装说明」「刷新列表」。手柄焦点应默认停在「确定」。
- [ ] 两个弹窗排队时，仅当前显示的错误复制。错误出现后再手动复制其他内容，等待和布局更新不能覆盖新内容。检查中文、繁体和较长译文，确认关闭后下一张原生弹窗恢复字号和位置。
- [ ] 将求助文本粘贴到本地记事本检查，不向其他人发送。只应包含本次有关的信息。关闭系统剪贴板写入的测试环境应显示截图提示。单机、房主、加入者分别检查身份、人数和版本，不得包含绝对路径、异常堆栈或房间标识。
- [ ] 自动扫描缺少说明文件的测试包，检查多包汇总与重复扫描去重。仅用合成测试夹具模拟恢复失败，不要损坏玩家实际安装的地图。
