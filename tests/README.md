# FastInit regression tests

Run all standalone regression projects from the repository root with the
.NET 10 SDK or a newer compatible SDK:

```powershell
./tests/run-tests.ps1
```

To run an individual regression:

```powershell
dotnet run --project tests/DirectoryPollingRegression.csproj -c Release
```

Each `*Regression.csproj` is an executable with explicit compile inputs and
no external test-framework packages. Independent intermediates and binaries
live under `tests/obj/` and `tests/bin/`.

## Coverage

| Suite | Behavior covered |
|---|---|
| WLoader | Shared bundle takeover with a dormant web loader and no web markers. Append `-- --active` to the individual run command to check the active loader in a fresh process. |
| BundleOptimization | UnityFS classification, LZMA-to-LZ4HC conversion, independent decoded hash, parallel encoding, cancellation/corruption, budget limits, atomic replacement, rollback after failed verification, unverified recovery notification, idempotent checks, work-directory cleanup |
| CatalogIdentity | Stable and versioned level-set IDs during extraction and cache reload, plus legacy metadata invalidation with bundle stamp retention |
| CatalogRefresh | Refresh scheduling, menu/transition guards, retry after failure, concurrent changes, automatic reload, manual refresh hints and nested extraction |
| DirectoryPolling | Filesystem snapshots, UTC stamps, rename/removal, locked files, background polling, shutdown and recovery |
| I18n | All 12 game languages × every `TextKey` non-empty, placeholder consistency, UTF-8 BOM, dynamic language fallback, player advice, map-specific evidence, delayed clipboard write and readback, dialog actions, deduplication and recovery warning priority |
| LevelAssetIndex | Address matching, ambiguity, separators, Unicode and invariant case |
| LevelInfoLoader | Selected asset request/fallback, request coalescing, cancellation, synchronous/asynchronous coordination |
| LoadingSettings | Four hidden loading keys, settings panel metadata, defaults, overrides, ignored legacy settings and memory budget bounds |
| NetworkTransitions | Request ownership, queueing, reconnects, handoff and save-view cancellation |
| SaveSelection | Repeated requests, event-system tokens, confirmation, cleanup, ownership and cancellation |

Each project compiles the relevant **current production source files directly**,
rather than relying on a stale plugin binary or a copied implementation. Suites
that need different game-facing boundary fakes are separate projects so their
Unity/Harmony/API stand-ins do not collide. Native Unity behavior, Mono-specific
behavior, actual Steam sessions and a deployed plug-in are not exercised here.
The tests never start Overcooked! 2 and never write to its installation.

Synthetic fixtures are generated in test build output. The tiny LZMA fixture is
a Base64-encoded independently compressed, deterministic byte pattern; see its
[fixture notes](BundleOptimization/Fixtures/README.md). Git tracks test code and
small reusable fixtures; build output and test results are ignored.
