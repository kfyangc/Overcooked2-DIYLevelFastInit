# macOS 和 Linux 独立进程复用游戏 Mono

**可行性判断**　Windows 和 macOS 可以共用一份 AnyCPU 托管转换器，前提是它只依赖两端运行时都支持的 API。macOS 还需要一个能加载游戏 Mono 动态库的原生宿主。1.11.0 的 [Worker](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/blob/v1.11.0/Worker/Worker.csproj) 目标为 `net472 / x64`，仅调整 [PlatformTarget](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/output#platformtarget) 无法补齐旧版 Mono 缺少的类库接口。

## 子进程如何启动

插件启动独立宿主并重定向标准输入、输出。宿主按 [Mono 嵌入指南](https://www.mono-project.com/docs/advanced/embedding/)配置程序集和配置文件目录（`mono_set_dirs`），再调用 `mono_jit_init_version` 初始化匹配游戏类库的运行时。用 `mono_domain_assembly_open` 加载托管 EXE 后，调用 `mono_jit_exec` 执行 `Main`，将 EXE 路径放在 `argv[0]`。宿主退出前调用 `mono_jit_cleanup`。Mono 在 2.8 更改过 ABI，须核对游戏实际动态库的导出与签名。

本次检查的 Mac 游戏仅提供 x86_64 Mono，宿主也应以 x86_64 运行。在 Apple Silicon 上，这条路径依赖系统提供 Rosetta。即使宿主是通用二进制，也须选中 x86_64 切片。[Apple 的 Rosetta 说明](https://developer.apple.com/documentation/apple-silicon/about-the-rosetta-translation-environment)明确指出，同一进程不能混用 arm64 和 x86_64 模块，动态加载的库也受此限制。

## 需要验证的项目接口

- [入口](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/blob/v1.11.0/Worker/Program.cs)要求 64 位进程并调用 `Console.IsInputRedirected` 和 `Console.IsOutputRedirected`。需按[游戏类库限制](../AGENTS.md)检查这些成员，并用真实重定向管道验证[握手](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/blob/v1.11.0/Resources/ConversionProtocol.cs)、批次结果和父进程关闭输入后的退出行为。
- [自动预算](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/blob/v1.11.0/Worker/MemoryBudget.cs)调用 Windows 的 `GlobalMemoryStatusEx`。可先传入非零固定预算，绕过采样器验证转换，再单独实现并验证 macOS 内存采样。

## 文件清单与离线验证

[SteamDB 收录的 Mac 版文件清单](https://steamdb.info/depot/728883/)显示，游戏包内有 `Contents/Frameworks/Mono/MonoEmbedRuntime/osx/libmono.0.dylib`、`Contents/Mono/etc/mono` 和 `Contents/Resources/Data/Managed/mscorlib.dll`。清单中未见独立的 `mono` 命令。文件名不能证明动态库的 CPU 架构或导出函数。

以 1.11.0 的转换器代码做离线实验。临时工程改为 .NET Framework 3.5 和 AnyCPU，编译时仅上述两个控制台属性报错。实验入口去掉这两项检查，并临时放宽位数限制以加载 Windows 游戏附带的 32 位 Mono。生产环境仍应要求 64 位，且握手里的 x64 字样不能代替实际位数检查。

在独立宿主中加载 Windows 游戏的 Mono，用 256 MiB 固定预算和真实管道转换一个合成 UnityFS 包。转换、验证、替换、清理均成功。随后在 Windows 64 位 CLR 下直接执行同一个托管文件，正确识别该包已转换。该实验未启动游戏，也未覆盖 macOS 的动态加载、文件替换、签名、自动预算或 Apple Silicon。

在 Mac 上可先从游戏的 `Overcooked2.app` 目录执行下列只读检查，再决定宿主架构。

```sh
lib=Contents/Frameworks/Mono/MonoEmbedRuntime/osx/libmono.0.dylib
file Contents/MacOS/Overcooked2 "$lib"
nm -gU "$lib" | grep -E '_mono_(set_dirs|set_assemblies_path|jit_init_version|domain_assembly_open|jit_exec|jit_cleanup)$'
```

其他构建也应先核对导出，再做独立进程验证。

## 按实际游戏文件验证

检查 Steam 原生发行包，未启动游戏。使用 `file` 核实架构，使用 `llvm-nm -gU`（Mach-O）及 `llvm-nm -D --defined-only`（ELF）核实动态库导出。

| 平台 | 游戏附带的运行库 | 原型进展 |
| --- | --- | --- |
| Windows | 32 位游戏 Mono | 64 位 Windows CLR 直接启动 AnyCPU 程序，独立于游戏 |
| 原生 Linux | `Overcooked2_Data/Mono/{x86,x86_64}/libmono.so` | Arch WSL2 中由 x86_64 宿主加载游戏的 64 位库，转换通过 |
| Intel Mac | `Contents/Frameworks/Mono/MonoEmbedRuntime/osx/libmono.0.dylib` | 游戏和库均只有 x86_64。已交叉编译对应宿主，尚未执行 |
| Apple 芯片 Mac | 与 Intel 版相同 | 需验证 Rosetta、签名、执行权限与实际子进程启动 |

三个平台的 `Managed/mscorlib.dll` SHA-256 均为 `D7D365D8F36C3F43F74FA7CF9EE96F029C79F250643736F8AA4D3ECCD57957D8`。原生库的行为仍可能不同。三个 Unix 动态库均导出上文的嵌入接口以及 `mono_set_assemblies_path` 和 `mono_config_parse`。

原型用同一份 C 源码，通过 `dlopen` 加载绝对路径指定的游戏动态库。Linux 指定 `Overcooked2_Data/Managed` 与 `Overcooked2_Data/Mono/etc`，子进程的动态库搜索路径包含 `Mono/x86_64`。Mac 计划使用 `Contents/Resources/Data/Managed` 与 `Contents/Mono/etc`。参考 [Mono 官方嵌入示例](https://github.com/mono/mono/blob/main/samples/embed/teste.c)，域版本选择 `v2.0.50727`。使用 Zig 交叉编译时显式设置目标，避免默认生成只支持较新系统的启动器。

```sh
zig cc -target x86_64-linux-gnu.2.17 -Os -o host-linux host.c -ldl
zig cc -target x86_64-macos.10.15 -Os -o host-mac host.c
```

本次编译出的 ELF 为 4,632 字节，Mach-O 为 16,958 字节。最低目标版本只代表构建设置。根据 [Apple 对 Rosetta 支持范围的说明](https://support.apple.com/en-us/102527)，从 macOS 28 起只对部分旧游戏保留翻译支持，外置宿主是否适用尚不明确。

## 双平台管道实验

独立实验使用 1.11.0 转换核心、.NET Framework 3.5、AnyCPU，保留 64 位进程检查，去掉两个不兼容的控制台属性，固定预算 256 MiB。使用 Node 父进程通过标准流发起协议握手和批次任务。测试目录名包含中文和空格，单批 8 个解压后各 2 MiB 的合成 UnityFS 包。

- Windows 与 Linux 使用同一份托管 EXE，双方均能转换并识别对方生成的 LZ4HC 文件。Linux 在 WSL 的本地临时目录及 Windows 挂载目录均完成转换。
- 并发清理时，Unity Mono 对刚被其他线程删除的记录可能抛出 `IsolatedStorageException`。实测出现无效记录日志，结果仍为 8/8 成功。实验版仅在此异常且记录路径已不可见时跳过，随后连续三批 24/24 成功，无该日志。正式实现还需区分访问被拒与确实不存在，保留真实恢复错误。
- 下一步应验证游戏内 Mono 作为父进程时的管道重定向、取消、缓存目录执行权限和 Mac 实机文件替换。动态预算需分别实现。宿主在握手前失败可回退到进程内，握手后异常应先确认进程终止、核对已完成文件和恢复记录，避免同时写入。
