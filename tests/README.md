# Offline regression tests

Run `./tests/run-tests.ps1` with the .NET 10 SDK. The synthetic fixtures stay in the test output directory. The runner never starts the game.

- BundleOptimization checks codec round trips, replacement recovery, automatic budget limits, pressure and recovery during scheduling, cached-set failures, incomplete results, dependency propagation and retry order.
- DirectoryPolling checks metadata changes, generated metadata exclusion, conversion stamps, cancellation and missing roots.
- WLoader exercises dormant and active loader states and checks that shared assets wait for conversion.

On 64-bit Windows with .NET Framework 4.7.2 or newer, run the following from the repository root. The x86 probe loads the built plugin without starting Unity and launches its embedded x64 worker on synthetic bundles. It checks mixed results, Unicode paths, timestamps, a 6 GiB scheduling budget, warm starts, startup failure, cancellation and executable cleanup.

```powershell
dotnet build -c Debug
dotnet run --project tests/WorkerProbe.csproj -- bin/Debug/DIYLevelFastInit.dll
```

Use `./tests/check-native.ps1 -GameDir "<game directory>"` for read-only inspection of the installed native DLL using Mono.Cecil. It checks hook names, fields and IL replacement sites.

Use `dotnet run --project tests/BundleOptimizationRegression.csproj -c Release -- --audit "<levels directory>"` to inspect signatures, compression and CAB metadata without conversion. This audit counts convertible LZMA files as eligible. It does not test replacement permissions or Unity loading.
