# Offline regression tests

Run `./tests/run-tests.ps1` with the .NET 10 SDK. The synthetic fixtures stay in the test output directory. The runner never starts the game.

- BundleOptimization checks codec round trips, replacement recovery, memory scheduling, cached-set failures, incomplete results, dependency propagation and retry order.
- DirectoryPolling checks metadata changes, generated metadata exclusion, conversion stamps, cancellation and missing roots.
- WLoader exercises dormant and active loader states with stubbed Unity calls.

Use `./tests/check-native.ps1 -GameDir "<game directory>"` for read-only inspection of the installed native DLL using Mono.Cecil. It checks hook names, fields and IL replacement sites.

Use `dotnet run --project tests/BundleOptimizationRegression.csproj -c Release -- --audit "<levels directory>"` to inspect signatures, compression and CAB metadata without conversion. This audit counts convertible LZMA files as eligible. It does not test replacement permissions or Unity loading.
