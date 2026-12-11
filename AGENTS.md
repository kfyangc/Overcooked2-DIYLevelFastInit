# AGENTS.md

面向 *Overcooked! 2* 的 BepInEx 5 插件（`.NET Framework 3.5` / `C# 7.3`），为 [OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) `0.10.0`、`0.11.0` 和 `0.11.1` 提供启动提速、原地 LZ4HC 转换、按需加载、内存回收与联机稳定性优化。

## 文档路由（按需查阅）

先判断当前任务涉及的分支，再读取对应文档，避免凭记忆猜测不变量：

- **构建、源码目录、回归测试或 OC2DIYLevel 版本反射契约** → [docs/development.md](docs/development.md)
- **修改任意子系统行为**（启动与 `catalog.index`、热刷新、`WLoaderInterop` 共享包、原地 LZ4HC 转换与编解码、按需加载与跨集/七池依赖、联机门控、选档保护、洗碗池修复、封面直读、内置资源读取失败拦截） → [docs/architecture.md](docs/architecture.md)
- **排查慢启动/卡顿/内存/联机日志，或整理实机回归项** → [docs/diagnostics.md](docs/diagnostics.md)
- **独立托管回归测试套件覆盖范围与单套入口** → [tests/README.md](tests/README.md)

## 快速命令

```powershell
# 构建插件（输出 bin/Release/DIYLevelFastInit.dll）
dotnet build -c Release -p:GameDir="<Overcooked! 2 安装目录>"

# 运行全部独立托管回归测试（不启动游戏、不改写游戏目录）
./tests/run-tests.ps1
```

## 全局硬约束

1. **程序集元数据名**：[DIYLevelFastInit.csproj](DIYLevelFastInit.csproj) 的 `<AssemblyName>` 必须保持 `OC2DIYLevelFastInit`（由构建后目标复制为 `DIYLevelFastInit.dll`），防止 Unity Mono 将共存的旧版 1.3 DLL 解析回同一简单名而导致新版不执行。
2. **Partial 声明顺序**：`FastInitPlugin` 与 `OnDemandResources` 的共享字段和初始化器集中保留在 [FastInitPlugin.cs](FastInitPlugin.cs) 与 [Resources/OnDemandResources.cs](Resources/OnDemandResources.cs) 中并维持原始声明顺序，不要在 partial 文件间移动初始化器。
3. **目录顺序不变量**：`levelSetInfos` 的最终顺序必须严格等于关卡集目录顺序（启动期间保持其子序列）；街机模组按列表位置映射关卡集，禁止仅按完成先后重排。
4. **插件目录解析**：始终通过 `typeof(DIYLevelAssetBundleManager).Assembly.Location` 获取 OC2DIYLevel 插件目录，不使用 `Assembly.GetExecutingAssembly()`。
5. **版本与署名同步**：修改版本时同步更新 [DIYLevelFastInit.csproj](DIYLevelFastInit.csproj) 的 `<Version>` 与 [FastInitPlugin.cs](FastInitPlugin.cs) 的 `PluginVersion`；修改 `ResourceFailures/` 或 `BundleCodecs/` 时保留 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 的归属声明。
6. **代码风格与编码**：注释使用极简英文（类级 `<summary>` + 必要单行 `//`）；中文仅用于面向用户的 UI 或本地化文本；含非 ASCII 字符的 `.cs` 文件必须保留 UTF-8 BOM（否则 `csc` 按系统代码页解析）。
7. **不要删除 [NuGet.config](NuGet.config)**，也不要修改游戏自带或 OC2DIYLevel 的原始 DLL。
8. **诚实汇报验证边界**：构建成功、Harmony 签名校验或离线测试通过均不代表 Unity 原生加载、原生 UI 或双人 Steam 联机已验证；汇报时明确区分已测路径与待实机验证项。

## 游戏自带 Mono / Unity 2017 坑点

以下问题在桌面 CLR 或编译期通常不会报错，但在游戏运行期会直接崩溃或静默失效：

- **`net35` / `C# 7.3` 限制**：不使用 `ValueTuple`，不在 `try/catch` 块内使用 `yield`。
- **缺失文件抛出 `IsolatedStorageException`**：游戏自带 Mono 的 `FileStream` / `MonoIO` 在文件或路径不存在时可能抛出 `System.IO.IsolatedStorage.IsolatedStorageException`，它直接继承 `Exception` 而非 `IOException`；所有缓存未命中与并发竞态处理必须覆盖该异常。
- **`FileStream` 构造函数重载缺失**：游戏 `mscorlib` 缺少 6 参数 `FileStream(..., FileOptions)` 重载；统一使用受支持的 5 参数带缓冲区重载。
- **禁止对闭合泛型方法打 Harmony 补丁**：该 Mono 共享引用类型泛型实例化，对 `PseudoPrefabManager.LoadAsset<T>` 等闭合泛型打补丁会导致类型参数丢失与原生崩溃；改为在非泛型调用点转发至未打补丁的泛型方法。
- **使用 `IOException` 而非 `InvalidDataException`**：后者虽可编译，但在游戏 Mono 运行期触发 `TypeLoadException`。
- **禁止使用 `JsonUtility` 序列化嵌套目录数据**：旧版 Unity 序列化器会丢弃关卡数组；沿用版本化二进制格式（`catalog.index`）。
- **Unity 模块引用**：仅引用 `UnityEngine.dll` 门面不够，必须保留 `CoreModule`、`AssetBundleModule`、`ImageConversionModule`、`IMGUIModule`、`TextRenderingModule`、`UnityEngine.UI`。
- **符号与 API 差异**：
  - 全局 `UIUtils` 会遮蔽 `OC2DIYLevel.UIUtils`，必须使用全限定名 `OC2DIYLevel.UIUtils`。
  - `[BepInDependency]` 使用单参数形式（双参数枚举重载在此版本无法解析）。
  - `Scene` 无公开 `handle` 属性，直接以 `Scene` 结构体作字典键。
- **Unity 异步请求不可取消**：等待超时（15 秒）仅记日志并继续等待同一请求；仅在请求已完成且失败后才允许同步回退，禁止对未完成请求并发发起二次加载。
- **UnityFS 独立块标志**：重打包的 LZ4HC 块仅写压缩位 `0x03`，绝不沿用源 LZMA 块的 `Streamed=0x40`（该 Unity 版本的流式 LZ4 回调恒定失败）。
