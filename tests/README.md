# Offline regression tests

Run `./tests/run-tests.ps1` with the .NET 10 SDK. The synthetic fixtures stay in the test output directory. The runner never starts the game.

- BundleOptimization checks codec round trips, replacement recovery, memory scheduling, cached-set failures, incomplete results, dependency propagation and retry order.
- It also runs a child process that rejects the manifest, returns partial or malformed reports, or exits successfully with missing results. These checks exercise the production pipe handling and local fallback.
- DirectoryPolling checks metadata changes, generated metadata exclusion, conversion stamps, cancellation and missing roots.
- WLoader exercises dormant and active loader states with stubbed Unity calls.

On Windows, run `dotnet run --project tests/WorkerProbe.csproj -c Release -- bin/Release/DIYLevelFastInit.dll` to verify the embedded converter, in-process fallback, cancellation and concurrent cleanup in a 32-bit test host.

Use `./tests/check-native.ps1 -GameDir "<game directory>"` for read-only inspection of the installed native DLL using Mono.Cecil. It checks hook names, fields and IL replacement sites.

Use `dotnet run --project tests/BundleOptimizationRegression.csproj -c Release -- --audit "<levels directory>"` to inspect signatures, compression and CAB metadata without conversion. This audit counts convertible LZMA files as eligible. It does not test replacement permissions or Unity loading.

### Native Linux or Intel Mac Mono probe

Build the hosts and plugin first. Build the same probe against the older game API with `dotnet build tests/WorkerProbe.csproj -c Release -p:MonoProbe=true`. The probe reads `FASTINIT_DLL` and creates disposable synthetic bundles in the temporary directory. On Linux, run from the repository root and supply the native game's data directory.

```sh
data="/absolute/path/to/Overcooked2_Data"
export FASTINIT_DLL="$PWD/bin/Release/DIYLevelFastInit.dll"
export LD_LIBRARY_PATH="$data/Mono/x86_64"
Worker/bin/host-linux "$LD_LIBRARY_PATH/libmono.so" "$data/Managed" "$data/Mono/etc" "$PWD/tests/bin/worker-probe/net35/WorkerProbe.exe"
```

For the macOS probe, set `contents` to the absolute path of `Overcooked2.app/Contents` and export `FASTINIT_DLL` as above. Run this on a Mac with a compatible Intel execution environment.

```sh
mono="$contents/Frameworks/Mono/MonoEmbedRuntime/osx"
Worker/bin/host-mac "$mono/libmono.0.dylib" "$contents/Resources/Data/Managed" "$contents/Mono/etc" "$PWD/tests/bin/worker-probe/net35/WorkerProbe.exe"
```

Check for the converter PID, the automatic budget sample, successful fallback with a deliberately unusable cache, 64 verified replacements, cancellation and cleanup. The probe never starts Unity.
