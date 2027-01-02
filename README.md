# DIYLevelFastInit

[中文说明](README_CN.md) · [Developer guide](docs/development.md) · [Release history](docs/releases/)

This development branch requires *Overcooked! 2*, BepInEx 5 and [OC2DIYLevel](https://github.com/gua248/Overcooked2-LevelEditor) **0.12.0 or later**. The integration targets the 0.12.0 API. Use a matching older release for earlier DIYLevel versions.

## Loading and compatibility

- Install only `DIYLevelFastInit.dll`. Conversion requires 64-bit Windows and .NET Framework 4.7.2 or newer. FastInit extracts its embedded x64 converter to the BepInEx cache on demand and removes it after normal exit. Batches with no conversion or recovery work skip the process.
- Conversion buffers use a separate address space. Unity assets remain subject to the game's 32-bit limit. Both processes share system RAM, CPU and disk. If the converter cannot start, sets awaiting conversion stay unavailable for that scan. Already usable sets can still load.
- Profile loading can continue while FastInit prepares DIY sets. The corner indicator shows progress. DIYLevel owns metadata, catalog generation, version checks and save selection.
- Additional shared bundles load asynchronously, with optional WLoader integration and duplicate detection.
- FastInit converts eligible LZMA bundles to independent LZ4HC blocks in place. **Back up original files first.** Successful verification and replacement discard the originals. Removing the plugin leaves converted files in place. Existing raw and LZ4 variants keep their format.
- Failed sets and identifiable dependents are excluded from the catalog. Shared bundles can fall back to the original file. The core `common` bundle is required for all DIY play.
- A five-second directory poll schedules a refresh at the frontend outside active sessions and selection checks. DIY entry is unavailable during preparation.
- Optional LevelBrowser direct launches build the selected kitchen configuration. The native world map keeps full-set configuration. Map runtimes manage their own special assets.
- Cross-set CAB dependencies load with the selected set. Gameplay fixes cover client washing counts above 15 plates and the destruction of large dirty plate stacks.

## Installation and recovery

Close the game. Back up the previous DLL outside `BepInEx/plugins/`. Install one copy at `BepInEx/plugins/DIYLevelFastInit.dll`. To roll back, close the game and restore the compatible backup.

For missing sets, look for `Excluded` in `BepInEx/LogOutput.log`. Repair the named files and wait for a refresh or restart. See [diagnostics](docs/diagnostics.md).

## Configuration

The `Loading` section of `BepInEx/config/oc2.diylevel.fastinit.cfg` supports these options.

| Option | Default | Purpose |
| --- | --- | --- |
| `AutoConversionMemoryBudget` | true | Adapt concurrency to available physical memory. Upgrades with a previous value other than 800 MiB keep fixed mode by default |
| `ConversionMemoryBudgetMiB` | 800 | Fixed scheduling budget in MiB, from 16 to 16384, used when automatic mode is off |
| `OptimizeSharedCommonBundlesOnStartup` | true | Convert additional shared bundles, excluding the core `common` |
| `TakeOverWLoaderSharedBundles` | true | Schedule compatible WLoader shared bundles |

Automatic mode normally uses half of available physical memory. Below 4 GiB available, it aims to leave 2 GiB for the game and system. The budget ranges from 128 MiB to 16 GiB, with an 800 MiB fallback if the memory query fails. The worker samples before scheduling more files and lets active conversions finish. Actual memory usage may exceed the estimate.
