# 开发与构建指南

本文档面向 `DIYLevelFastInit` 的开发者与贡献者，说明本地构建、源码结构、回归测试与版本兼容契约。

## 环境要求

- .NET SDK（运行独立回归测试需 `.NET 10 SDK` 或更高兼容版本；编译插件本身通过 `Microsoft.NETFramework.ReferenceAssemblies.net35` 面向 `.NET Framework 3.5` / `C# 7.3`）
- 本地安装的 *Overcooked! 2*（含 BepInEx 5 与 OC2DIYLevel `0.10.0` / `0.11.0` / `0.11.1`），用于提供编译期引用的游戏与插件程序集

## 构建命令

```powershell
dotnet build -c Release -p:GameDir="<Overcooked! 2 安装目录>"
```

- 产物路径：`bin/Release/DIYLevelFastInit.dll`（同时生成 `bin/Release/OC2DIYLevelFastInit.dll`）
- 保留仓库根目录的 [NuGet.config](../NuGet.config)，项目依赖其显式配置的 `nuget.org` 源
- 本项目仅重建 `DIYLevelFastInit.dll`，不修改游戏本体或 `OC2DIYLevel.dll`

### 为什么 `AssemblyName` 与发布文件名不同

[DIYLevelFastInit.csproj](../DIYLevelFastInit.csproj) 将 `<AssemblyName>` 设为 `OC2DIYLevelFastInit`，但构建后目标（`CopyPluginToPublishedName`）会将其复制为历史发布名 `bin/Release/DIYLevelFastInit.dll`：

- Unity Mono 在执行第二次 `Assembly.LoadFile` 时，若程序集元数据简单名与已加载程序集相同，会直接复用先加载的映像。
- 若旧版 1.3 系列 `DIYLevelFastInit.dll` 仍留在插件目录中，相同程序集名会导致新版类型被静默替换，新版检测与卸载提示永远不会运行。
- 修改文件名不会改变 PE 内的程序集元数据名，因此保持 `AssemblyName = OC2DIYLevelFastInit` 并复制输出为 `DIYLevelFastInit.dll` 可同时兼顾历史文件名与冲突检测。

### 版本号同步

修改版本时，需同步更新以下两处：

1. [DIYLevelFastInit.csproj](../DIYLevelFastInit.csproj) 中的 `<Version>`
2. [FastInitPlugin.cs](../FastInitPlugin.cs) 中的 `PluginVersion`（BepInEx 属性仅接受标准数字版本段，如 `1.10.0`，预发布后缀留在 csproj `<Version>` 与发布说明中）

## 源码目录结构

| 路径 | 职责 |
| --- | --- |
| `FastInitPlugin.cs` | 插件入口、GUID/版本常量、共享字段声明与核心生命周期钩子 |
| `Plugin/` | 同步 `common` 初始化、启动/热刷新进度显示、配置绑定、冲突与重复 `common*` 弹窗 |
| `Catalog/` | 轻量元数据模型、`catalog.index` 统一索引、后台启动扫描、4 线程元数据预取池、`SerializedCatalogReader`、场景目录缓存、发现与 5 秒目录轮询/热刷新 |
| `Frontend/` | 关卡集菜单修复与动态更新、DIY 选档状态机与选档界面保留/输入锁 |
| `Networking/` | 远端客机 `LevelLoadByName` 消息深拷贝与延后进图队列、洗碗池脏盘计数事件修复、整摞脏盘单实体销毁修复 |
| `Resources/` | `OnDemandResources` 核心调度、`InfoBundleGraph` 跨集 CAB 依赖图、`LevelAssetIndex`、`InfoBundleOptimizer` / `InfoBundleOptimizationBatch` 原地转换、配置工厂与释放回收、`QichiResources` 七池适配 |
| `ResourceFailures/` | 集成自 `ResourceReadFailureBlocker`（Github@CH3NGY2）的资源观测器、失败门禁、原生多语言弹窗与独立会话日志 |
| `Previews/` | `DirectCoverReader` 纯托管 UnityFS 封面直读、`ThumbnailCache` 纯内存 LRU 与 `OC2StageThumbnailPreview` 适配 |
| `Diagnostics/` | 启动分阶段计时（`StartupTimings`）与场景材质只读审计（`AuditSceneMaterials`） |
| `Infrastructure/` | 协程宿主与异步等待辅助（`FastInitHost`）、`WLoaderInterop` 共享包并行调度与接管、统一 12 语种本地化模块（`I18n.cs`）、`Box` |
| `BundleCodecs/` | 公开域 LZMA SDK 解码子集、流式 `UnityFsRepacker` 与 `Lz4BlockEncoder`（128 KiB LZ4HC） |
| `tests/` | 独立托管代码回归测试套件（构建插件时由 csproj `DefaultItemExcludes` 排除） |
| `docs/` | 开发者文档与各版本 12 语种 `releases/` 发布说明归档 |

> `FastInitPlugin` 与 `OnDemandResources` 均通过 `partial` 拆分为多个文件以保持既有反射与 Harmony 契约。所有共享字段及初始化器必须保留在核心文件（`FastInitPlugin.cs`、`Resources/OnDemandResources.cs`）并维持原有声明顺序，避免依赖编译文件顺序。

## 回归测试

项目根目录运行全部离线托管回归测试：

```powershell
./tests/run-tests.ps1
```

运行单个测试项目示例：

```powershell
dotnet run --project tests/BundleOptimizationRegression.csproj -c Release
```

每个 `*Regression.csproj` 直接编译当前生产源码与隔离替身，不启动游戏，也不改写游戏目录。各套件覆盖范围与局限见 [tests/README.md](../tests/README.md)。

注意：离线测试无法覆盖 Unity 原生 AssetBundle 加载、游戏自带 Mono 行为、原生 UI 与真实 Steam 联机；涉及原生边界的改动须按 [diagnostics.md](diagnostics.md) 进行实机回归。

## 与 OC2DIYLevel 的互操作契约

单个 DLL 同时兼容 OC2DIYLevel `0.10.0`、`0.11.0` 和 `0.11.1`：

- 通过反射（`AccessTools.Field` / 方法查找）绑定的关键私有成员：`commonBundle`、`diyLevelCover`、`diyLevelGameSessionPrefab`、`configTemplateSO`、`Instance`、`levelSetSelectionMenu`、`AddLevelSetButton`。目标插件升级时需对照其反编译源码重新核验。
- `LevelConfigFactory` 按当前安装版本绑定 `SetupConfig` 签名；在 `0.11.1` 上需在设置 `commonBundle` 之前初始化标准与持久战模板描述符。
- `InstallRecipeHooks` 自动识别版本差异：`0.10` 挂钩 `RecipeHelper.GetOrderDefinitionNodeCustomRecipeOptional`，`0.11`+ 反射挂钩 `CustomRecipeOptionalRegister.GetOrderDefinitionNode`。
- `EnsureResolvedReferences` 对 `0.11.1` 独有字段（`levelType`、`recipeListSOs`、`scriptedRecipes`、`hordeLevelConfig` 及持久战类型）一律通过反射读取，禁止直接强类型引用（否则在 `0.10.0` / `0.11.0` 上加载失败）。

## 第三方署名

若修改 `ResourceFailures/` 或 `BundleCodecs/` 中的改编代码，须同步核对并保留 [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) 中的原作者署名与许可说明。
