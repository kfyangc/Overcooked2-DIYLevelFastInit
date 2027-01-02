# macOS 独立进程复用游戏 Mono

**可行性判断**　Windows 和 macOS 可以共用一份 AnyCPU 托管转换器，前提是它只依赖两端运行时都支持的 API。macOS 还需要一个能加载游戏 Mono 动态库的原生宿主。1.11.0 的 [Worker](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/blob/v1.11.0/Worker/Worker.csproj) 目标为 `net472 / x64`，仅调整 [PlatformTarget](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/output#platformtarget) 无法补齐旧版 Mono 缺少的类库接口。

## 子进程如何启动

插件启动独立宿主并重定向标准输入、输出。宿主按 [Mono 嵌入指南](https://www.mono-project.com/docs/advanced/embedding/)配置程序集和配置文件目录（`mono_set_dirs`），再调用 `mono_jit_init_version` 初始化匹配游戏类库的运行时。用 `mono_domain_assembly_open` 加载托管 EXE 后，调用 `mono_jit_exec` 执行 `Main`，将 EXE 路径放在 `argv[0]`。宿主退出前调用 `mono_jit_cleanup`。Mono 在 2.8 更改过 ABI，须核对游戏实际动态库的导出与签名。

若游戏仅提供 x86_64 Mono，宿主也应以 x86_64 运行。在 Apple Silicon 上，这条路径依赖系统提供 Rosetta。即使宿主是通用二进制，也须选中 x86_64 切片。[Apple 的 Rosetta 说明](https://developer.apple.com/documentation/apple-silicon/about-the-rosetta-translation-environment)明确指出，同一进程不能混用 arm64 和 x86_64 模块，动态加载的库也受此限制。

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

若导出齐全，先用宿主和合成包验证两种 Mac 环境。若缺少 `mono_jit_exec`，可进一步检查 `mono_runtime_invoke` 等接口。共用一份托管转换器仍需单独构建并分发宿主，可将宿主和转换器一并嵌入插件。
