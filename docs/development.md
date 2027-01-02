# 开发与构建指南

本文档面向 `DIYLevelFastInit` 的开发者与贡献者，说明本地构建、源码结构、回归测试与版本兼容契约。

## 环境要求

- .NET SDK（运行独立回归测试需 `.NET 10 SDK` 或更高兼容版本；编译插件本身通过 `Microsoft.NETFramework.ReferenceAssemblies.net35` 面向 `.NET Framework 3.5` / `C# 7.3`）
- 本地安装的 *Overcooked! 2*（含 BepInEx 5 与 OC2DIYLevel `0.12.0`），用于提供编译期引用的游戏与插件程序集

## 构建命令

转换器使用 .NET Framework 3.5 API 和 AnyCPU。两个原生启动器由同一份 [host.c](../Worker/host.c) 交叉编译。首次构建或修改启动器后需要 POSIX sh 和 Zig（验证版本 0.17.0）。构建目标会运行 `sh Worker/build-hosts.sh`。Windows 上也可以先从仓库根目录执行 `wsl --exec sh Worker/build-hosts.sh`，再执行下方命令。宿主和转换器由插件内嵌，发布只需一个 DLL。

```powershell
dotnet build -c Release -p:GameDir="<Overcooked! 2 安装目录>"
```

- 产物路径：`bin/Release/DIYLevelFastInit.dll`（同时生成 `bin/Release/OC2DIYLevelFastInit.dll`）
- 保留仓库根目录的 [NuGet.config](../NuGet.config)，项目依赖其显式配置的 `nuget.org` 源
- 本项目仅重建 `DIYLevelFastInit.dll`，不修改游戏本体或 `OC2DIYLevel.dll`

### 为什么 `AssemblyName` 与发布文件名不同

[DIYLevelFastInit.csproj](../DIYLevelFastInit.csproj) 将 `<AssemblyName>` 设为 `OC2DIYLevelFastInit`，但构建后目标（`CopyPluginToPublishedName`）会将其复制为历史发布名 `bin/Release/DIYLevelFastInit.dll`：

- Unity Mono 在执行第二次 `Assembly.LoadFile` 时，若程序集元数据简单名与已加载程序集相同，会直接复用先加载的映像。
- 若旧版 1.3 系列 `DIYLevelFastInit.dll` 仍留在插件目录中，相同程序集名会导致新版类型被静默替换，新版冲突检测将无法运行。
- 修改文件名不会改变 PE 内的程序集元数据名，因此保持 `AssemblyName = OC2DIYLevelFastInit` 并复制输出为 `DIYLevelFastInit.dll` 可同时兼顾历史文件名与冲突检测。

### 版本号同步

修改版本时，需同步更新以下两处：

1. [DIYLevelFastInit.csproj](../DIYLevelFastInit.csproj) 中的 `<Version>`
2. [FastInitPlugin.cs](../FastInitPlugin.cs) 中的 `PluginVersion`（BepInEx 属性仅接受标准数字版本段，如 `1.10.0`，预发布后缀留在 csproj `<Version>` 与发布说明中）

## 源码与验证

- `FastInitPlugin.cs` 和 `Plugin/NativeLoading.cs` 负责插件生命周期、原生初始化、目录发布和 LevelBrowser 直达。
- `Resources/` 与 `BundleCodecs/` 负责转换、CAB 依赖和关卡集隔离。
- `Catalog/` 负责目录变化检测。缓存格式由 OC2DIYLevel 维护。
- `Infrastructure/` 负责 WLoader 共享包和本地化，`Networking/` 保留两项脏盘修复。

运行 `./tests/run-tests.ps1`，再用 `./tests/check-native.ps1 -GameDir "<游戏目录>"` 检查所装插件的原生契约。

参阅[架构](architecture.md)、[离线测试](../tests/README.md)、[实机验证](diagnostics.md)与[第三方署名](../THIRD_PARTY_NOTICES.md)。
